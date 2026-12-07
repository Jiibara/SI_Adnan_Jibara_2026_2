
using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class CompraRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT c.*,
               f.fornecedor          AS fornecedor_nome,
               f.nome_fantasia       AS fornecedor_nome_fantasia,
               cp.condicao_pagamento AS condicao_nome
          FROM compras c
          LEFT JOIN fornecedores f ON f.id_fornecedor = c.id_fornecedor
          LEFT JOIN condicoes_pagamentos cp ON cp.id_condicao_pagamento = c.id_condicao_pagamento
        """;

    public async Task<IEnumerable<Compras>> ListarAsync()
    {
        var lista = new List<Compras>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            ORDER BY c.numero_compra DESC
            """);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<IEnumerable<Compras>> ListarPorFornecedorAsync(int idFornecedor)
    {
        var lista = new List<Compras>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE c.id_fornecedor = @idFornecedor
            ORDER BY c.numero_compra DESC
            """);
        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<IEnumerable<Compras>> ListarPendentesAsync(int idFornecedor)
    {
        var lista = new List<Compras>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE c.id_fornecedor = @idFornecedor
              AND c.situacao IN ('PENDENTE', 'ABERTA', 'PARCIAL')
            ORDER BY c.numero_compra DESC
            """);
        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Compras?> ObterAsync(int numeroCompra)
    {
        Compras compra;

        await using (var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE c.numero_compra = @numeroCompra
            """))
        {
            cmd.Parameters.AddWithValue("@numeroCompra", numeroCompra);
            await using var rd = await cmd.ExecuteReaderAsync();

            if (!await rd.ReadAsync())
                return null;

            compra = Mapear(rd);
        }

        compra.Produtos = await ListarProdutosAsync(numeroCompra);
        return compra;
    }

    public async Task<Compras> InserirAsync(Compras body)
    {
        ValidarDatas(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using (var cmd = new NpgsqlCommand("""
                INSERT INTO compras
                    (id_fornecedor, data_compra, data_previsao_entrega,
                     id_condicao_pagamento, valor_produtos, valor_desconto,
                     valor_frete, valor_seguro, outras_despesas, valor_total,
                     observacoes, situacao)
                VALUES
                    (@idFornecedor, @dataCompra, @dataPrevisaoEntrega,
                     @idCondicao, @valorProdutos, @valorDesconto,
                     @valorFrete, @valorSeguro, @outrasDespesas, @valorTotal,
                     @observacoes, @situacao)
                RETURNING numero_compra;
                """, con, tx))
            {
                Parametros(cmd, body);
                body.NumeroCompra = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            foreach (var item in body.Produtos ?? [])
            {
                item.IdFornecedor = body.IdFornecedor;
                await InserirItemAsync(con, tx, body.NumeroCompra, item);
            }
        });

        return body;
    }

    public async Task AtualizarAsync(Compras body)
    {
        ValidarDatas(body);

        _ = await ObterAsync(body.NumeroCompra)
            ?? throw new KeyNotFoundException("Compra não encontrada.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using (var cmd = new NpgsqlCommand("""
                UPDATE compras
                   SET id_fornecedor = @idFornecedor,
                       data_compra = @dataCompra,
                       data_previsao_entrega = @dataPrevisaoEntrega,
                       id_condicao_pagamento = @idCondicao,
                       valor_produtos = @valorProdutos,
                       valor_desconto = @valorDesconto,
                       valor_frete = @valorFrete,
                       valor_seguro = @valorSeguro,
                       outras_despesas = @outrasDespesas,
                       valor_total = @valorTotal,
                       observacoes = @observacoes,
                       situacao = @situacao
                 WHERE numero_compra = @numeroCompra;
                """, con, tx))
            {
                Parametros(cmd, body);
                cmd.Parameters.AddWithValue("@numeroCompra", body.NumeroCompra);

                if (await cmd.ExecuteNonQueryAsync() == 0)
                    throw new KeyNotFoundException("Compra não encontrada.");
            }

            await using (var del = new NpgsqlCommand("""
                DELETE FROM produtos_compras
                 WHERE numero_compra = @numeroCompra;
                """, con, tx))
            {
                del.Parameters.AddWithValue("@numeroCompra", body.NumeroCompra);
                await del.ExecuteNonQueryAsync();
            }

            foreach (var item in body.Produtos ?? [])
                await InserirItemAsync(con, tx, body.NumeroCompra, item);
        });
    }

    public async Task ExcluirAsync(int numeroCompra)
    {
        await using var cmd = db.CreateCommand("""
            DELETE FROM compras
             WHERE numero_compra = @numeroCompra;
            """);
        cmd.Parameters.AddWithValue("@numeroCompra", numeroCompra);

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new KeyNotFoundException("Compra não encontrada.");
    }

    private async Task<List<ProdutosCompras>> ListarProdutosAsync(int numeroCompra)
    {
        var lista = new List<ProdutosCompras>();

        await using var cmd = db.CreateCommand("""
            SELECT pc.*, p.produto, p.unidade
              FROM produtos_compras pc
              LEFT JOIN produtos p ON p.id_produto = pc.id_produto
             WHERE pc.numero_compra = @numeroCompra
             ORDER BY pc.id_produto ASC
            """);
        cmd.Parameters.AddWithValue("@numeroCompra", numeroCompra);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearItem(rd));

        return lista;
    }

    private static async Task InserirItemAsync(
    NpgsqlConnection con,
    NpgsqlTransaction tx,
    int numeroCompra,
    ProdutosCompras item)
    {
        await using var cmd = new NpgsqlCommand("""
        INSERT INTO produtos_compras
            (numero_compra, id_fornecedor, id_produto, quantidade, valor_unitario,
             desconto_percentual, desconto_valor, valor_total,
             rateio_frete, rateio_seguro, rateio_outras, custo_final)
        VALUES
            (@numeroCompra, @idFornecedor, @idProduto, @quantidade, @valorUnitario,
             @descontoPercentual, @descontoValor, @valorTotal,
             @rateioFrete, @rateioSeguro, @rateioOutras, @custoFinal);
        """, con, tx);

        cmd.Parameters.AddWithValue("@numeroCompra", numeroCompra);
        cmd.Parameters.AddWithValue("@idFornecedor", item.IdFornecedor);
        cmd.Parameters.AddWithValue("@idProduto", item.IdProduto);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@valorUnitario", item.ValorUnitario);
        cmd.Parameters.AddWithValue("@descontoPercentual", item.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", item.DescontoValor);
        cmd.Parameters.AddWithValue("@valorTotal", item.ValorTotal);
        cmd.Parameters.AddWithValue("@rateioFrete", item.RateioFrete);
        cmd.Parameters.AddWithValue("@rateioSeguro", item.RateioSeguro);
        cmd.Parameters.AddWithValue("@rateioOutras", item.RateioOutras);
        cmd.Parameters.AddWithValue("@custoFinal", item.CustoFinal);

        await cmd.ExecuteNonQueryAsync();
    }

    private static void ValidarDatas(Compras compra)
    {
        if (compra.DataPrevisaoEntrega is { } previsao &&
            previsao.Date < compra.DataCompra.Date)
        {
            throw new InvalidOperationException(
                "A previsão de entrega não pode ser anterior à data da compra.");
        }
    }

    private static void Parametros(NpgsqlCommand cmd, Compras c)
    {
        cmd.Parameters.AddWithValue("@idFornecedor", c.IdFornecedor);
        cmd.Parameters.AddWithValue("@dataCompra", c.DataCompra.Date);
        cmd.Parameters.AddWithValue("@dataPrevisaoEntrega", (object?)c.DataPrevisaoEntrega?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCondicao", (object?)c.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@valorProdutos", c.ValorProdutos);
        cmd.Parameters.AddWithValue("@valorDesconto", c.ValorDesconto);
        cmd.Parameters.AddWithValue("@valorFrete", c.ValorFrete);
        cmd.Parameters.AddWithValue("@valorSeguro", c.ValorSeguro);
        cmd.Parameters.AddWithValue("@outrasDespesas", c.OutrasDespesas);
        cmd.Parameters.AddWithValue("@valorTotal", c.ValorTotal);
        cmd.Parameters.AddWithValue("@observacoes", (object?)c.Observacoes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@situacao", c.Situacao);
    }

    private static Compras Mapear(NpgsqlDataReader rd) => new()
    {
        NumeroCompra = rd.GetInt32(rd.GetOrdinal("numero_compra")),
        IdFornecedor = rd.GetInt32(rd.GetOrdinal("id_fornecedor")),
        DataCompra = rd.GetDateTime(rd.GetOrdinal("data_compra")),
        DataPrevisaoEntrega = rd.IsDBNull(rd.GetOrdinal("data_previsao_entrega")) ? null : rd.GetDateTime(rd.GetOrdinal("data_previsao_entrega")),
        IdCondicaoPagamento = rd.IsDBNull(rd.GetOrdinal("id_condicao_pagamento")) ? null : rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
        ValorProdutos = rd.GetDecimal(rd.GetOrdinal("valor_produtos")),
        ValorDesconto = rd.GetDecimal(rd.GetOrdinal("valor_desconto")),
        ValorFrete = rd.GetDecimal(rd.GetOrdinal("valor_frete")),
        ValorSeguro = rd.GetDecimal(rd.GetOrdinal("valor_seguro")),
        OutrasDespesas = rd.GetDecimal(rd.GetOrdinal("outras_despesas")),
        ValorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total")),
        Observacoes = rd.IsDBNull(rd.GetOrdinal("observacoes")) ? null : rd.GetString(rd.GetOrdinal("observacoes")),
        Situacao = rd.GetString(rd.GetOrdinal("situacao")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Fornecedor = new Fornecedores
        {
            IdFornecedor = rd.GetInt32(rd.GetOrdinal("id_fornecedor")),
            Fornecedor = rd.IsDBNull(rd.GetOrdinal("fornecedor_nome")) ? null : rd.GetString(rd.GetOrdinal("fornecedor_nome")),
            NomeFantasia = rd.IsDBNull(rd.GetOrdinal("fornecedor_nome_fantasia")) ? null : rd.GetString(rd.GetOrdinal("fornecedor_nome_fantasia"))
        },
        Condicao = rd.IsDBNull(rd.GetOrdinal("condicao_nome")) ? null : new CondicaoPagamentos
        {
            IdCondicaoPagamento = rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
            CondicaoPagamento = rd.GetString(rd.GetOrdinal("condicao_nome"))
        }
    };

    private static ProdutosCompras MapearItem(NpgsqlDataReader rd) => new()
    {
        NumeroCompra = rd.GetInt32(rd.GetOrdinal("numero_compra")),
        IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
        Quantidade = rd.GetDecimal(rd.GetOrdinal("quantidade")),
        ValorUnitario = rd.GetDecimal(rd.GetOrdinal("valor_unitario")),
        DescontoPercentual = rd.GetDecimal(rd.GetOrdinal("desconto_percentual")),
        DescontoValor = rd.GetDecimal(rd.GetOrdinal("desconto_valor")),
        ValorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total")),
        RateioFrete = rd.IsDBNull(rd.GetOrdinal("rateio_frete")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_frete")),
        RateioSeguro = rd.IsDBNull(rd.GetOrdinal("rateio_seguro")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_seguro")),
        RateioOutras = rd.IsDBNull(rd.GetOrdinal("rateio_outras")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_outras")),
        CustoFinal = rd.IsDBNull(rd.GetOrdinal("custo_final")) ? 0 : rd.GetDecimal(rd.GetOrdinal("custo_final")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Produto = new Produtos
        {
            IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
            Produto = rd.IsDBNull(rd.GetOrdinal("produto")) ? null : rd.GetString(rd.GetOrdinal("produto")),
            Unidade = rd.IsDBNull(rd.GetOrdinal("unidade")) ? null : rd.GetString(rd.GetOrdinal("unidade"))
        }
    };
}
