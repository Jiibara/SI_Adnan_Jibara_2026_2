
using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class DefeitosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_defeito, defeito, id_tipo_defeito, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Defeitos>> ListarAsync()
    {
        var lista = new List<Defeitos>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM defeitos ORDER BY id_defeito ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Defeitos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM defeitos WHERE id_defeito = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    // idsProcedimentos = procedimentos sugeridos do defeito; null não mexe neles.
    public async Task<Defeitos> InserirAsync(Defeitos d, IEnumerable<int>? idsProcedimentos = null)
    {
        d.IdDefeito = await banco.TransacaoAsync(async (con, tx) =>
        {
            int id;
            await using (var cmd = new NpgsqlCommand("""
                INSERT INTO defeitos (defeito, id_tipo_defeito, ativo)
                VALUES (@defeito, @id_tipo_defeito, @ativo)
                RETURNING id_defeito;
                """, con, tx))
            {
                Parametros(cmd, d);
                id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            if (idsProcedimentos is not null)
                await GravarProcedimentosAsync(con, tx, id, idsProcedimentos);

            return id;
        });

        return d;
    }

    public async Task AtualizarAsync(Defeitos d, IEnumerable<int>? idsProcedimentos = null)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE defeitos
                   SET defeito = @defeito,
                       id_tipo_defeito = @id_tipo_defeito,
                       ativo = @ativo
                 WHERE id_defeito = @id;
                """, con, tx);
            Parametros(cmd, d);
            cmd.Parameters.AddWithValue("@id", d.IdDefeito);

            await cmd.ExecuteNonQueryAsync();

            if (idsProcedimentos is not null)
                await GravarProcedimentosAsync(con, tx, d.IdDefeito, idsProcedimentos);
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM defeitos WHERE id_defeito = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    // ───── Procedimentos sugeridos (scripts/defeitos-procedimentos.sql) ─────

    // Procedimentos ligados ao defeito. Null se a tabela ainda não existe.
    public async Task<List<Procedimentos>?> ListarProcedimentosAsync(int idDefeito)
    {
        if (!await ProcedimentosInstaladoAsync()) return null;

        var lista = new List<Procedimentos>();
        await using var cmd = db.CreateCommand("""
            SELECT p.id_procedimento, p.procedimento, p.ativo
              FROM defeitos_procedimentos dp
              JOIN procedimentos p ON p.id_procedimento = dp.id_procedimento
             WHERE dp.id_defeito = @id
             ORDER BY p.procedimento
            """);
        cmd.Parameters.AddWithValue("@id", idDefeito);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearProcedimento(rd));

        return lista;
    }

    // Procedimentos ativos que entram sozinhos numa OS com esses defeitos (sem repetir).
    public async Task<List<Procedimentos>> ListarProcedimentosSugeridosAsync(IReadOnlyCollection<int> idsDefeito)
    {
        var lista = new List<Procedimentos>();
        if (idsDefeito.Count == 0 || !await ProcedimentosInstaladoAsync()) return lista;

        await using var cmd = db.CreateCommand("""
            SELECT DISTINCT p.id_procedimento, p.procedimento, p.ativo
              FROM defeitos_procedimentos dp
              JOIN procedimentos p ON p.id_procedimento = dp.id_procedimento
             WHERE dp.id_defeito = ANY(@ids)
               AND COALESCE(p.ativo, true)
             ORDER BY p.procedimento
            """);
        cmd.Parameters.AddWithValue("@ids", idsDefeito.ToArray());
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearProcedimento(rd));

        return lista;
    }

    // Chamado na abertura da OS, na mesma transação, depois de gravar os defeitos dela:
    // coloca no checklist os procedimentos ativos sugeridos (sem checagem). Devolve quantos entraram.
    public static async Task<int> IncluirProcedimentosNaOsAsync(NpgsqlConnection con, NpgsqlTransaction tx, int numeroOs)
    {
        if (!await ProcedimentosInstaladoAsync(con, tx)) return 0;

        await using var cmd = new NpgsqlCommand("""
            INSERT INTO procedimentos_os (numero_os, id_procedimento, checagem)
            SELECT DISTINCT @numeroOs, dp.id_procedimento, false
              FROM defeitos_os dos
              JOIN defeitos_procedimentos dp ON dp.id_defeito = dos.id_defeito
              JOIN procedimentos p ON p.id_procedimento = dp.id_procedimento
             WHERE dos.numero_os = @numeroOs
               AND COALESCE(p.ativo, true)
            ON CONFLICT (numero_os, id_procedimento) DO NOTHING;
            """, con, tx);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);

        return await cmd.ExecuteNonQueryAsync();
    }

    private static async Task GravarProcedimentosAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, int idDefeito, IEnumerable<int> idsProcedimentos)
    {
        if (!await ProcedimentosInstaladoAsync(con, tx))
            throw new InvalidOperationException(
                "Os procedimentos sugeridos ainda não estão disponíveis no banco (rode scripts/defeitos-procedimentos.sql).");

        await using (var del = new NpgsqlCommand(
            "DELETE FROM defeitos_procedimentos WHERE id_defeito = @id;", con, tx))
        {
            del.Parameters.AddWithValue("@id", idDefeito);
            await del.ExecuteNonQueryAsync();
        }

        foreach (var idProcedimento in idsProcedimentos.Distinct())
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO defeitos_procedimentos (id_defeito, id_procedimento)
                VALUES (@idDefeito, @idProcedimento);
                """, con, tx);
            cmd.Parameters.AddWithValue("@idDefeito", idDefeito);
            cmd.Parameters.AddWithValue("@idProcedimento", idProcedimento);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private const string SqlInstalado = "SELECT to_regclass('public.defeitos_procedimentos') IS NOT NULL";

    public async Task<bool> ProcedimentosInstaladoAsync()
    {
        await using var cmd = db.CreateCommand(SqlInstalado);
        return await cmd.ExecuteScalarAsync() is true;
    }

    private static async Task<bool> ProcedimentosInstaladoAsync(NpgsqlConnection con, NpgsqlTransaction tx)
    {
        await using var cmd = new NpgsqlCommand(SqlInstalado, con, tx);
        return await cmd.ExecuteScalarAsync() is true;
    }

    private static Procedimentos MapearProcedimento(NpgsqlDataReader rd) => new()
    {
        IdProcedimento = rd.GetInt32(0),
        Procedimento = rd.GetString(1),
        Ativo = rd.IsDBNull(2) ? null : rd.GetBoolean(2)
    };

    private static void Parametros(NpgsqlCommand cmd, Defeitos d)
    {
        cmd.Parameters.AddWithValue("@defeito", d.Defeito);
        cmd.Parameters.AddWithValue("@id_tipo_defeito", (object?)d.IdTipoDefeito ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)d.Ativo ?? DBNull.Value);
    }

    private static Defeitos Mapear(NpgsqlDataReader rd) => new()
    {
        IdDefeito = rd.GetInt32(rd.GetOrdinal("id_defeito")),
        Defeito = rd.GetString(rd.GetOrdinal("defeito")),
        IdTipoDefeito = rd.IsDBNull(rd.GetOrdinal("id_tipo_defeito")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_tipo_defeito")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}
