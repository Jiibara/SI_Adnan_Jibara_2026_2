using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class CidadesRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "c.id_cidade, c.cidade, c.ddd, c.id_estado, c.ativo, " +
        "c.data_criacao, c.data_ultima_alteracao, c.id_usuario_ultima_alteracao, " +
        "e.uf, e.estado, e.id_pais, e.ativo AS estado_ativo";

    public async Task<IEnumerable<Cidades>> ListarAsync()
    {
        var lista = new List<Cidades>();
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM cidades c
              LEFT JOIN estados e ON e.id_estado = c.id_estado
             ORDER BY c.id_cidade ASC
            """);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    // Várias cidades (com o estado) numa consulta só: usado pelas listas de clientes, fornecedores e
    // transportadores, que precisam só das cidades das linhas, não de todas.
    public static async Task<Dictionary<int, Cidades>> ListarPorIdsAsync(NpgsqlDataSource db, IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, Cidades>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM cidades c
              LEFT JOIN estados e ON e.id_estado = c.id_estado
             WHERE c.id_cidade = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = Mapear(rd);
            mapa[item.IdCidade] = item;
        }
        return mapa;
    }

    public async Task<Cidades?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM cidades c
              LEFT JOIN estados e ON e.id_estado = c.id_estado
             WHERE c.id_cidade = @id
            """);
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Cidades> InserirAsync(Cidades c)
    {
        c.IdCidade = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO cidades (cidade, ddd, id_estado, ativo)
            VALUES (@cidade, @ddd, @id_estado, @ativo)
            RETURNING id_cidade;
            """, con, tx);
            Parametros(cmd, c);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return c;
    }

    public async Task AtualizarAsync(Cidades c)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE cidades
                   SET cidade = @cidade,
                       ddd = @ddd,
                       id_estado = @id_estado,
                       ativo = @ativo
                 WHERE id_cidade = @id;
                """, con, tx);
            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCidade);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM cidades WHERE id_cidade = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Cidades c)
    {
        cmd.Parameters.AddWithValue("@cidade", c.Cidade);
        cmd.Parameters.AddWithValue("@ddd", (object?)c.DDD ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id_estado", (object?)c.IdEstado ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)c.Ativo ?? DBNull.Value);
    }

    private static Cidades Mapear(NpgsqlDataReader rd) => new()
    {
        IdCidade = rd.GetInt32(rd.GetOrdinal("id_cidade")),
        Cidade = rd.GetString(rd.GetOrdinal("cidade")),
        DDD = rd.IsDBNull(rd.GetOrdinal("ddd")) ? null : rd.GetString(rd.GetOrdinal("ddd")),
        IdEstado = rd.IsDBNull(rd.GetOrdinal("id_estado")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_estado")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Estado = rd.IsDBNull(rd.GetOrdinal("uf")) ? null : new Estados
        {
            IdEstado = rd.GetInt32(rd.GetOrdinal("id_estado")),
            Uf = rd.IsDBNull(rd.GetOrdinal("uf")) ? null : rd.GetString(rd.GetOrdinal("uf")).TrimEnd(),
            Estado = rd.IsDBNull(rd.GetOrdinal("estado")) ? "" : rd.GetString(rd.GetOrdinal("estado")),
            IdPais = rd.IsDBNull(rd.GetOrdinal("id_pais")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_pais")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("estado_ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("estado_ativo"))
        }
    };
}