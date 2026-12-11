using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class ServicosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_servico, servico, valor, id_categoria_servico, ativo";

    public async Task<IEnumerable<Servicos>> ListarAsync()
    {
        var lista = new List<Servicos>();

        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM servicos ORDER BY id_servico ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        var categorias = await ListarCategoriasAsync(lista.Select(s => s.IdCategoriaServico).Where(id => id > 0));

        foreach (var s in lista)
        {
            if (s.IdCategoriaServico > 0) s.CategoriasServico = categorias.GetValueOrDefault(s.IdCategoriaServico);
        }

        return lista;
    }

    public async Task<Servicos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM servicos WHERE id_servico = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var s = Mapear(rd);
        await rd.CloseAsync();

        if (s.IdCategoriaServico > 0)
            s.CategoriasServico = await ObterCategoriaAsync(s.IdCategoriaServico);

        return s;
    }

    public async Task<Servicos> InserirAsync(Servicos s)
    {
        s.IdServico = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO servicos
                    (servico, valor, id_categoria_servico, ativo)
                VALUES
                    (@servico, @valor, @idCategoriaServico, @ativo)
                RETURNING id_servico;
                """, con, tx);

            Parametros(cmd, s);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });

        return s;
    }

    public async Task AtualizarAsync(Servicos s)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE servicos
                   SET servico = @servico,
                       valor = @valor,
                       id_categoria_servico = @idCategoriaServico,
                       ativo = @ativo
                 WHERE id_servico = @id;
                """, con, tx);

            Parametros(cmd, s);
            cmd.Parameters.AddWithValue("@id", s.IdServico);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM servicos WHERE id_servico = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Servicos s)
    {
        cmd.Parameters.AddWithValue("@servico", s.Servico);
        cmd.Parameters.AddWithValue("@valor", s.Valor);
        cmd.Parameters.AddWithValue("@idCategoriaServico", s.IdCategoriaServico > 0 ? s.IdCategoriaServico : DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)s.Ativo ?? DBNull.Value);
    }

    private async Task<CategoriasServico?> ObterCategoriaAsync(int id) =>
        (await ListarCategoriasAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, CategoriasServico>> ListarCategoriasAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, CategoriasServico>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM categorias_servicos
            WHERE id_categoria_servico = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new CategoriasServico
            {
                IdCategoriaServico = rd.GetInt32(rd.GetOrdinal("id_categoria_servico")),
                CategoriaServico = rd.GetString(rd.GetOrdinal("categoria_servico")),
                Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
                DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
                DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
            };
            mapa[item.IdCategoriaServico] = item;
        }

        return mapa;
    }

    private static Servicos Mapear(NpgsqlDataReader rd) => new()
    {
        IdServico = rd.GetInt32(rd.GetOrdinal("id_servico")),
        Servico = rd.GetString(rd.GetOrdinal("servico")),
        Valor = rd.GetDecimal(rd.GetOrdinal("valor")),
        IdCategoriaServico = rd.IsDBNull(rd.GetOrdinal("id_categoria_servico")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_categoria_servico")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo"))
    };
}