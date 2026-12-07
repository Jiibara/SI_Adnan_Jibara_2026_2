using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class MarcasRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_marca, marca, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Marcas>> ListarAsync()
    {
        var lista = new List<Marcas>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM Marcas ORDER BY id_marca ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Marcas?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM Marcas WHERE id_marca = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Marcas> InserirAsync(Marcas m)
    {
        m.IdMarca = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO Marcas (marca, ativo)
            VALUES (@marca, @ativo)
            RETURNING id_marca;
            """, con, tx);
            Parametros(cmd, m);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return m;
    }

    public async Task AtualizarAsync(Marcas m)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE Marcas
                   SET marca = @marca,
                       ativo = @ativo
                 WHERE id_marca = @id;
                """, con, tx);
            Parametros(cmd, m);
            cmd.Parameters.AddWithValue("@id", m.IdMarca);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM Marcas WHERE id_marca = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Marcas m)
    {
        cmd.Parameters.AddWithValue("@marca", m.Marca);
        cmd.Parameters.AddWithValue("@ativo", (object?)m.Ativo ?? DBNull.Value);
    }

    private static Marcas Mapear(NpgsqlDataReader rd) => new()
    {
        IdMarca = rd.GetInt32(rd.GetOrdinal("id_marca")),
        Marca = rd.GetString(rd.GetOrdinal("marca")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}