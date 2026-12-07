using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class TiposDefeitoRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_tipo_defeito, tipo_defeito, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<TiposDefeito>> ListarAsync()
    {
        var lista = new List<TiposDefeito>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM tipos_defeitos ORDER BY id_tipo_defeito ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<TiposDefeito?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM tipos_defeitos WHERE id_tipo_defeito = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<TiposDefeito> InserirAsync(TiposDefeito t)
    {
        t.IdTipoDefeito = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO tipos_defeitos (tipo_defeito, ativo)
            VALUES (@tipo_defeito, @ativo)
            RETURNING id_tipo_defeito;
            """, con, tx);
            Parametros(cmd, t);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return t;
    }

    public async Task AtualizarAsync(TiposDefeito t)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE tipos_defeitos
                   SET tipo_defeito = @tipo_defeito,
                       ativo = @ativo
                 WHERE id_tipo_defeito = @id;
                """, con, tx);
            Parametros(cmd, t);
            cmd.Parameters.AddWithValue("@id", t.IdTipoDefeito);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM tipos_defeitos WHERE id_tipo_defeito = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, TiposDefeito t)
    {
        cmd.Parameters.AddWithValue("@tipo_defeito", t.TipoDefeito);
        cmd.Parameters.AddWithValue("@ativo", (object?)t.Ativo ?? DBNull.Value);
    }

    private static TiposDefeito Mapear(NpgsqlDataReader rd) => new()
    {
        IdTipoDefeito = rd.GetInt32(rd.GetOrdinal("id_tipo_defeito")),
        TipoDefeito = rd.GetString(rd.GetOrdinal("tipo_defeito")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}