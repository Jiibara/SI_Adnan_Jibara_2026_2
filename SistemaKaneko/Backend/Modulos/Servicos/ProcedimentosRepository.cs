using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class ProcedimentosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "Id_procedimento, procedimento, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Procedimentos>> ListarAsync()
    {
        var lista = new List<Procedimentos>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM procedimentos ORDER BY id_procedimento ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Procedimentos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM procedimentos WHERE id_procedimento = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Procedimentos> InserirAsync(Procedimentos p)
    {
        p.IdProcedimento = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO procedimentos (procedimento, ativo)
                VALUES (@procedimento, @ativo)
                RETURNING id_procedimento, data_criacao, data_ultima_alteracao;
                """, con, tx);

            Parametros(cmd, p);

            await using var rd = await cmd.ExecuteReaderAsync();
            await rd.ReadAsync();

            p.DataCriacao = rd.GetDateTime(1);
            p.DataUltimaAlteracao = rd.GetDateTime(2);
            return rd.GetInt32(0);
        });

        return p;
    }

    public async Task AtualizarAsync(Procedimentos p)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE procedimentos
                   SET procedimento = @procedimento,
                       ativo = @ativo
                 WHERE id_procedimento = @id;
                """, con, tx);
            Parametros(cmd, p);
            cmd.Parameters.AddWithValue("@id", p.IdProcedimento);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM procedimentos WHERE id_procedimento = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Procedimentos p)
    {
        cmd.Parameters.AddWithValue("@procedimento", p.Procedimento);
        cmd.Parameters.AddWithValue("@ativo", (object?)p.Ativo ?? DBNull.Value);
    }

    private static Procedimentos Mapear(NpgsqlDataReader rd) => new()
    {
        IdProcedimento = rd.GetInt32(rd.GetOrdinal("id_procedimento")),
        Procedimento = rd.GetString(rd.GetOrdinal("procedimento")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}