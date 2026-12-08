using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

// saldo e custo_medio só são alterados por MovimentoEstoqueRepository (notas de entrada/saída).
// O cadastro de produto nunca grava esses campos, senão uma tela aberta com dados antigos
// sobrescreveria o estoque calculado pelas movimentações.
public class ProdutosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT p.id_produto, p.produto, p.unidade, p.id_marca, p.id_categoria_produto,
               p.preco_compra, p.preco_venda, p.saldo, p.custo_medio, p.ativo,
               p.data_criacao, p.data_ultima_alteracao, p.id_usuario_ultima_alteracao,
               m.marca, m.ativo AS marca_ativo,
               c.categoria_produto, c.ativo AS categoria_ativo
          FROM produtos p
          LEFT JOIN marcas m ON m.id_marca = p.id_marca
          LEFT JOIN categorias_produtos c ON c.id_categoria_produto = p.id_categoria_produto
        """;

    public async Task<IEnumerable<Produtos>> ListarAsync()
    {
        var lista = new List<Produtos>();

        await using var cmd = db.CreateCommand($"{SelectBase} ORDER BY p.id_produto");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Produtos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"{SelectBase} WHERE p.id_produto = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Produtos> InserirAsync(Produtos p)
    {
        p.IdProduto = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO produtos
                    (produto, unidade, id_marca, id_categoria_produto, preco_compra, preco_venda, ativo)
                VALUES
                    (@produto, @unidade, @idMarca, @idCategoriaProduto, @precoCompra, @precoVenda, @ativo)
                RETURNING id_produto;
                """, con, tx);

            Parametros(cmd, p);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });

        p.Saldo = 0;
        p.CustoMedio = 0;
        return p;
    }

    public async Task AtualizarAsync(Produtos p)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE produtos
                   SET produto = @produto,
                       unidade = @unidade,
                       id_marca = @idMarca,
                       id_categoria_produto = @idCategoriaProduto,
                       preco_compra = @precoCompra,
                       preco_venda = @precoVenda,
                       ativo = @ativo
                 WHERE id_produto = @id;
                """, con, tx);

            Parametros(cmd, p);
            cmd.Parameters.AddWithValue("@id", p.IdProduto);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand("DELETE FROM produtos WHERE id_produto = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Produtos p)
    {
        cmd.Parameters.AddWithValue("@produto", p.Produto);
        cmd.Parameters.AddWithValue("@unidade", p.Unidade);
        cmd.Parameters.AddWithValue("@idMarca", p.IdMarca > 0 ? p.IdMarca : DBNull.Value);
        cmd.Parameters.AddWithValue("@idCategoriaProduto", p.IdCategoriaProduto > 0 ? p.IdCategoriaProduto : DBNull.Value);
        cmd.Parameters.AddWithValue("@precoCompra", p.PrecoCompra);
        cmd.Parameters.AddWithValue("@precoVenda", p.PrecoVenda);
        cmd.Parameters.AddWithValue("@ativo", (object?)p.Ativo ?? DBNull.Value);
    }

    private static Produtos Mapear(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        var p = new Produtos
        {
            IdProduto = rd.GetInt32(O("id_produto")),
            Produto = rd.GetString(O("produto")),
            Unidade = rd.GetString(O("unidade")),
            IdMarca = rd.IsDBNull(O("id_marca")) ? 0 : rd.GetInt32(O("id_marca")),
            IdCategoriaProduto = rd.IsDBNull(O("id_categoria_produto")) ? 0 : rd.GetInt32(O("id_categoria_produto")),
            PrecoCompra = rd.IsDBNull(O("preco_compra")) ? 0 : rd.GetDecimal(O("preco_compra")),
            PrecoVenda = rd.IsDBNull(O("preco_venda")) ? 0 : rd.GetDecimal(O("preco_venda")),
            Saldo = rd.GetDecimal(O("saldo")),
            CustoMedio = rd.GetDecimal(O("custo_medio")),
            Ativo = rd.IsDBNull(O("ativo")) ? null : rd.GetBoolean(O("ativo")),
            DataCriacao = rd.GetDateTime(O("data_criacao")),
            DataUltimaAlteracao = rd.GetDateTime(O("data_ultima_alteracao")),
            IdUsuarioUltimaAlteracao = rd.IsDBNull(O("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(O("id_usuario_ultima_alteracao"))
        };

        if (!rd.IsDBNull(O("marca")))
        {
            p.Marca = new Marcas
            {
                IdMarca = p.IdMarca,
                Marca = rd.GetString(O("marca")),
                Ativo = !rd.IsDBNull(O("marca_ativo")) && rd.GetBoolean(O("marca_ativo"))
            };
        }

        if (!rd.IsDBNull(O("categoria_produto")))
        {
            p.CategoriasProduto = new CategoriasProduto
            {
                IdCategoriaProduto = p.IdCategoriaProduto,
                CategoriaProduto = rd.GetString(O("categoria_produto")),
                Ativo = !rd.IsDBNull(O("categoria_ativo")) && rd.GetBoolean(O("categoria_ativo"))
            };
        }

        return p;
    }
}
