using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Tests.Infra;

// Monta os dados de cada teste direto no banco. Cada cadastro recebe um sufixo aleatório, então os testes
// não dependem uns dos outros nem dos dados que já existem no kerp_teste (e podem rodar várias vezes).
public static class Cenario
{
    public static string Sufixo() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    public static async Task<int> CriarFornecedorAsync(NpgsqlDataSource db)
    {
        var idCidade = await CriarCidadeAsync(db);
        await using var cmd = db.CreateCommand(
            "INSERT INTO fornecedores (fornecedor, id_cidade, ativo) VALUES (@nome, @cidade, TRUE) RETURNING id_fornecedor");
        cmd.Parameters.AddWithValue("@nome", "FORNECEDOR TESTE " + Sufixo());
        cmd.Parameters.AddWithValue("@cidade", idCidade);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public static async Task<int> CriarClienteAsync(NpgsqlDataSource db)
    {
        var idCidade = await CriarCidadeAsync(db);
        await using var cmd = db.CreateCommand(
            "INSERT INTO clientes (cliente, apelido, id_cidade, ativo) VALUES (@nome, @nome, @cidade, TRUE) RETURNING id_cliente");
        cmd.Parameters.AddWithValue("@nome", "CLIENTE TESTE " + Sufixo());
        cmd.Parameters.AddWithValue("@cidade", idCidade);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // Produto novo: saldo 0 e custo médio 0 (com marca e categoria próprias, que são obrigatórias).
    public static async Task<int> CriarProdutoAsync(NpgsqlDataSource db)
    {
        await using var cmd = db.CreateCommand("""
            WITH marca AS (
                INSERT INTO marcas (marca, ativo) VALUES ('MARCA ' || @sufixo, TRUE) RETURNING id_marca
            ), categoria AS (
                INSERT INTO categorias_produtos (categoria_produto, ativo) VALUES ('CAT ' || @sufixo, TRUE) RETURNING id_categoria_produto
            )
            INSERT INTO produtos (produto, unidade, id_marca, id_categoria_produto, ativo)
            SELECT 'PROD ' || @sufixo, 'UN', marca.id_marca, categoria.id_categoria_produto, TRUE
              FROM marca, categoria
            RETURNING id_produto
            """);
        cmd.Parameters.AddWithValue("@sufixo", Sufixo());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // Cidade nova (com país e estado próprios), para os cadastros que exigem cidade.
    public static async Task<int> CriarCidadeAsync(NpgsqlDataSource db)
    {
        await using var cmd = db.CreateCommand("""
            WITH pais AS (
                INSERT INTO paises (pais, ativo) VALUES ('PAIS ' || @sufixo, TRUE) RETURNING id_pais
            ), estado AS (
                INSERT INTO estados (estado, uf, id_pais, ativo)
                SELECT 'ESTADO ' || @sufixo, 'TS', id_pais, TRUE FROM pais RETURNING id_estado
            )
            INSERT INTO cidades (cidade, id_estado, ativo)
            SELECT 'CIDADE ' || @sufixo, id_estado, TRUE FROM estado
            RETURNING id_cidade
            """);
        cmd.Parameters.AddWithValue("@sufixo", Sufixo());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public static async Task<int> CriarFormaPagamentoAsync(NpgsqlDataSource db)
    {
        await using var cmd = db.CreateCommand(
            "INSERT INTO formas_pagamentos (forma_pagamento, ativo) VALUES (@nome, TRUE) RETURNING id_forma_pagamento");
        cmd.Parameters.AddWithValue("@nome", "FORMA " + Sufixo());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // Condição de pagamento com as parcelas informadas (percentual, dias após a emissão).
    public static async Task<int> CriarCondicaoAsync(NpgsqlDataSource db, params (decimal Percentual, int Dias)[] parcelas)
    {
        await using var con = await db.OpenConnectionAsync();

        int idForma;
        await using (var cmd = new NpgsqlCommand(
            "INSERT INTO formas_pagamentos (forma_pagamento, ativo) VALUES (@nome, TRUE) RETURNING id_forma_pagamento", con))
        {
            cmd.Parameters.AddWithValue("@nome", "FORMA " + Sufixo());
            idForma = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        int idCondicao;
        await using (var cmd = new NpgsqlCommand("""
            INSERT INTO condicoes_pagamentos (condicao_pagamento, numero_parcela, ativo)
            VALUES (@nome, @qtd, TRUE) RETURNING id_condicao_pagamento
            """, con))
        {
            cmd.Parameters.AddWithValue("@nome", "CONDICAO " + Sufixo());
            cmd.Parameters.AddWithValue("@qtd", parcelas.Length);
            idCondicao = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        for (var i = 0; i < parcelas.Length; i++)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO parcelas (id_condicao_pagamento, numero_parcela, percentual, dias, id_forma_pagamento)
                VALUES (@condicao, @numero, @percentual, @dias, @forma)
                """, con);
            cmd.Parameters.AddWithValue("@condicao", idCondicao);
            cmd.Parameters.AddWithValue("@numero", i + 1);
            cmd.Parameters.AddWithValue("@percentual", parcelas[i].Percentual);
            cmd.Parameters.AddWithValue("@dias", parcelas[i].Dias);
            cmd.Parameters.AddWithValue("@forma", idForma);
            await cmd.ExecuteNonQueryAsync();
        }

        return idCondicao;
    }

    // Nota de entrada PENDENTE com um item (custo final = valor unitário, sem frete/desconto).
    public static NotasEntradas NotaEntrada(string numero, int idFornecedor, int idCondicao,
        int idProduto, int quantidade, decimal valorUnitario)
    {
        var total = quantidade * valorUnitario;
        return new NotasEntradas
        {
            Numero = numero,
            Modelo = "55",
            Serie = "1",
            IdFornecedor = idFornecedor,
            DataEmissao = DateTime.Today,
            TipoFrete = "CIF",
            ValorProdutos = total,
            ValorTotal = total,
            IdCondicaoPagamento = idCondicao,
            Produtos =
            [
                new ProdutosNotaEntrada
                {
                    IdProduto = idProduto,
                    Quantidade = quantidade,
                    ValorUnitario = valorUnitario,
                    ValorTotal = total,
                    CustoFinal = valorUnitario
                }
            ]
        };
    }

    // Nota de saída (produtos) PENDENTE com um item; o número é gerado ao gravar.
    public static NotasSaidas NotaSaida(int idCliente, int idCondicao, int idProduto, decimal quantidade, decimal valorUnitario)
    {
        var total = quantidade * valorUnitario;
        return new NotasSaidas
        {
            Modelo = "55",
            Serie = "1",
            IdCliente = idCliente,
            DataEmissao = DateTime.Today,
            TipoFrete = "CIF",
            TipoNota = TiposNotaSaida.Produto,
            ValorProdutos = total,
            ValorTotal = total,
            IdCondicaoPagamento = idCondicao,
            Produtos =
            [
                new ProdutosNotaSaida
                {
                    IdProduto = idProduto,
                    Quantidade = quantidade,
                    ValorUnitario = valorUnitario,
                    ValorTotal = total,
                    CustoFinal = valorUnitario
                }
            ]
        };
    }

    public static async Task<(decimal Saldo, decimal CustoMedio)> EstoqueAsync(NpgsqlDataSource db, int idProduto)
    {
        await using var cmd = db.CreateCommand("SELECT saldo, custo_medio FROM produtos WHERE id_produto = @id");
        cmd.Parameters.AddWithValue("@id", idProduto);
        await using var rd = await cmd.ExecuteReaderAsync();
        await rd.ReadAsync();
        return (rd.GetDecimal(0), rd.GetDecimal(1));
    }

    public static async Task<string> SituacaoNotaEntradaAsync(NpgsqlDataSource db, string numero, int idFornecedor)
    {
        await using var cmd = db.CreateCommand("""
            SELECT situacao FROM notas_entrada
             WHERE numero = @numero AND modelo = '55' AND serie = '1' AND id_fornecedor = @fornecedor
            """);
        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@fornecedor", idFornecedor);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }
}
