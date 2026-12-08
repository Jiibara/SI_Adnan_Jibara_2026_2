using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class CategoriasServicoRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_categoria_servico, categoria_servico, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<CategoriasServico>> ListarAsync()
    {
        var lista = new List<CategoriasServico>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM categorias_servicos ORDER BY id_categoria_servico ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<CategoriasServico?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM categorias_servicos WHERE id_categoria_servico = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<CategoriasServico> InserirAsync(CategoriasServico c)
    {
        c.IdCategoriaServico = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO categorias_servicos (categoria_servico, ativo)
            VALUES (@categoria_servico, @ativo)
            RETURNING id_categoria_servico;
            """, con, tx);
            Parametros(cmd, c);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return c;
    }

    public async Task AtualizarAsync(CategoriasServico c)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE categorias_servicos
                   SET categoria_servico = @categoria_servico,
                       ativo = @ativo
                 WHERE id_categoria_servico = @id;
                """, con, tx);
            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCategoriaServico);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM categorias_servicos WHERE id_categoria_servico = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, CategoriasServico c)
    {
        cmd.Parameters.AddWithValue("@categoria_servico", c.CategoriaServico);
        cmd.Parameters.AddWithValue("@ativo", (object?)c.Ativo ?? DBNull.Value);
    }

    private static CategoriasServico Mapear(NpgsqlDataReader rd) => new()
    {
        IdCategoriaServico = rd.GetInt32(rd.GetOrdinal("id_categoria_servico")),
        CategoriaServico = rd.GetString(rd.GetOrdinal("categoria_servico")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}