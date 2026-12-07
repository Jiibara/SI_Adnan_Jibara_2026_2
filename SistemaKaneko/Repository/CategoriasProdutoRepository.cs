using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class CategoriasProdutoRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_categoria_produto, categoria_produto, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<CategoriasProduto>> ListarAsync()
    {
        var lista = new List<CategoriasProduto>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM categorias_produtos ORDER BY id_categoria_produto ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<CategoriasProduto?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM categorias_produtos WHERE id_categoria_produto = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<CategoriasProduto> InserirAsync(CategoriasProduto c)
    {
        c.IdCategoriaProduto = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO categorias_produtos (categoria_produto, ativo)
            VALUES (@categoria_produto, @ativo)
            RETURNING id_categoria_produto;
            """, con, tx);
            Parametros(cmd, c);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return c;
    }

    public async Task AtualizarAsync(CategoriasProduto c)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE categorias_produtos
                   SET categoria_produto = @categoria_produto,
                       ativo = @ativo
                 WHERE id_categoria_produto = @id;
                """, con, tx);
            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCategoriaProduto);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM categorias_produtos WHERE id_categoria_produto = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, CategoriasProduto c)
    {
        cmd.Parameters.AddWithValue("@categoria_produto", c.CategoriaProduto);
        cmd.Parameters.AddWithValue("@ativo", (object?)c.Ativo ?? DBNull.Value);
    }

    private static CategoriasProduto Mapear(NpgsqlDataReader rd) => new()
    {
        IdCategoriaProduto = rd.GetInt32(rd.GetOrdinal("id_categoria_produto")),
        CategoriaProduto = rd.GetString(rd.GetOrdinal("categoria_produto")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}