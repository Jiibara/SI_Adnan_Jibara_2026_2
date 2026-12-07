using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class AparelhosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_aparelho, aparelho, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Aparelhos>> ListarAsync()
    {
        var lista = new List<Aparelhos>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM aparelhos ORDER BY id_aparelho ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Aparelhos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM aparelhos WHERE id_aparelho = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Aparelhos> InserirAsync(Aparelhos a)
    {
        a.IdAparelho = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO aparelhos (aparelho, ativo)
            VALUES (@aparelho, @ativo)
            RETURNING id_aparelho;
            """, con, tx);
            Parametros(cmd, a);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return a;
    }

    public async Task AtualizarAsync(Aparelhos a)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE aparelhos
                   SET aparelho = @aparelho,
                       ativo = @ativo
                 WHERE id_aparelho = @id;
                """, con, tx);
            Parametros(cmd, a);
            cmd.Parameters.AddWithValue("@id", a.IdAparelho);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM aparelhos WHERE id_aparelho = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Aparelhos a)
    {
        cmd.Parameters.AddWithValue("@aparelho", a.Aparelho);
        cmd.Parameters.AddWithValue("@ativo", (object?)a.Ativo ?? DBNull.Value);
    }

    private static Aparelhos Mapear(NpgsqlDataReader rd) => new()
    {
        IdAparelho = rd.GetInt32(rd.GetOrdinal("id_aparelho")),
        Aparelho = rd.GetString(rd.GetOrdinal("aparelho")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}