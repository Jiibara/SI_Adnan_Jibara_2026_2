
using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class ModelosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "m.id_modelo, m.modelo, m.id_marca, m.ativo, " +
        "m.data_criacao, m.data_ultima_alteracao, m.id_usuario_ultima_alteracao, " +
        "p.marca, p.ativo AS marca_ativo";

    public async Task<IEnumerable<Modelos>> ListarAsync()
    {
        var lista = new List<Modelos>();

        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM modelos m
              LEFT JOIN marcas p ON p.id_marca = m.id_marca
             ORDER BY m.id_modelo ASC
            """);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Modelos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM modelos m
              LEFT JOIN marcas p ON p.id_marca = m.id_marca
             WHERE m.id_modelo = @id
            """);

        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Modelos> InserirAsync(Modelos m)
    {
        m.IdModelo = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO modelos (modelo, id_marca, ativo)
                VALUES (@modelo, @idMarca, @ativo)
                RETURNING id_modelo;
                """, con, tx);

            Parametros(cmd, m);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });

        return m;
    }

    public async Task AtualizarAsync(Modelos m)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE modelos
                   SET modelo = @modelo,
                       id_marca = @idMarca,
                       ativo = @ativo
                 WHERE id_modelo = @id;
                """, con, tx);

            Parametros(cmd, m);
            cmd.Parameters.AddWithValue("@id", m.IdModelo);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM modelos WHERE id_modelo = @id");

        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Modelos m)
    {
        cmd.Parameters.AddWithValue("@modelo", (object?)m.Modelo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idMarca", m.IdMarca);
        cmd.Parameters.AddWithValue("@ativo", (object?)m.Ativo ?? DBNull.Value);
    }

    private static Modelos Mapear(NpgsqlDataReader rd) => new()
    {
        IdModelo = rd.GetInt32(rd.GetOrdinal("id_modelo")),
        Modelo = rd.IsDBNull(rd.GetOrdinal("modelo")) ? null : rd.GetString(rd.GetOrdinal("modelo")),
        IdMarca = rd.GetInt32(rd.GetOrdinal("id_marca")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Marca = rd.IsDBNull(rd.GetOrdinal("marca")) ? null : new Marcas
        {
            IdMarca = rd.GetInt32(rd.GetOrdinal("id_marca")),
            Marca = rd.GetString(rd.GetOrdinal("marca")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("marca_ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("marca_ativo"))
        }
    };
}
