using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class EstadosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "e.id_estado, e.uf, e.estado, e.id_pais, e.ativo, " +
        "e.data_criacao, e.data_ultima_alteracao, e.id_usuario_ultima_alteracao, " +
        "p.pais, p.sigla, p.ddi, p.moeda, p.ativo AS pais_ativo";

    public async Task<IEnumerable<Estados>> ListarAsync()
    {
        var lista = new List<Estados>();

        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM estados e
              LEFT JOIN paises p ON p.id_pais = e.id_pais
             ORDER BY e.id_estado ASC
            """);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Estados?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM estados e
              LEFT JOIN paises p ON p.id_pais = e.id_pais
             WHERE e.id_estado = @id
            """);

        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Estados> InserirAsync(Estados e)
    {
        e.IdEstado = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO estados (uf, estado, id_pais, ativo)
            VALUES (@uf, @estado, @idPais, @ativo)
            RETURNING id_estado;
            """, con, tx);

            Parametros(cmd, e);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });

        return e;
    }

    public async Task AtualizarAsync(Estados e)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE estados
                   SET uf = @uf,
                       estado = @estado,
                       id_pais = @idPais,
                       ativo = @ativo
                 WHERE id_estado = @id;
                """, con, tx);

            Parametros(cmd, e);
            cmd.Parameters.AddWithValue("@id", e.IdEstado);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM estados WHERE id_estado = @id");

        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Estados e)
    {
        cmd.Parameters.AddWithValue("@uf", (object?)e.Uf ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@estado", (object?)e.Estado ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idPais", e.IdPais);
        cmd.Parameters.AddWithValue("@ativo", (object?)e.Ativo ?? DBNull.Value);
    }

    private static Estados Mapear(NpgsqlDataReader rd) => new()
    {
        IdEstado = rd.GetInt32(rd.GetOrdinal("id_estado")),
        Uf = rd.IsDBNull(rd.GetOrdinal("uf")) ? null : rd.GetString(rd.GetOrdinal("uf")).TrimEnd(),
        Estado = rd.IsDBNull(rd.GetOrdinal("estado")) ? null : rd.GetString(rd.GetOrdinal("estado")),
        IdPais = rd.GetInt32(rd.GetOrdinal("id_pais")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Pais = rd.IsDBNull(rd.GetOrdinal("pais")) ? null : new Paises
        {
            IdPais = rd.GetInt32(rd.GetOrdinal("id_pais")),
            Pais = rd.GetString(rd.GetOrdinal("pais")),
            Sigla = rd.IsDBNull(rd.GetOrdinal("sigla")) ? null : rd.GetString(rd.GetOrdinal("sigla")).TrimEnd(),
            Ddi = rd.IsDBNull(rd.GetOrdinal("ddi")) ? null : rd.GetString(rd.GetOrdinal("ddi")),
            Moeda = rd.IsDBNull(rd.GetOrdinal("moeda")) ? null : rd.GetString(rd.GetOrdinal("moeda")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("pais_ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("pais_ativo"))
        }
    };
}