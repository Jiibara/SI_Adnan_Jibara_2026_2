using Npgsql;
using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Pedido de compra (UC201) e a importação dele na nota de entrada (UC202, RN206).
[Collection(ColecaoBanco.Nome)]
public class ComprasTestes(BancoTeste banco)
{
    private CompraRepository Repo() => new(banco.Db, banco.Banco());
    private NotaEntradaRepository Notas() => new(banco.Db, banco.Banco());

    private static Compras Compra(int idFornecedor, string situacao = "ABERTA", params (int IdProduto, decimal Qtd, decimal Valor)[] itens) => new()
    {
        IdFornecedor = idFornecedor,
        DataCompra = DateTime.Today,
        Situacao = situacao,
        ValorProdutos = itens.Sum(i => i.Qtd * i.Valor),
        ValorTotal = itens.Sum(i => i.Qtd * i.Valor),
        Produtos = itens.Select(i => new ProdutosCompras
        {
            IdProduto = i.IdProduto,
            Quantidade = i.Qtd,
            ValorUnitario = i.Valor,
            ValorTotal = i.Qtd * i.Valor,
            CustoFinal = i.Valor
        }).ToList()
    };

    private async Task<Compras> CriarCompraAsync(int idFornecedor, string situacao = "ABERTA")
    {
        var produto = await Cenario.CriarProdutoAsync(banco.Db);
        return await Repo().InserirAsync(Compra(idFornecedor, situacao, (produto, 2, 10)));
    }

    // Fornecedor gravado em cada item (produtos_compras.id_fornecedor), que a tela não preenche.
    private async Task<List<int>> FornecedoresDosItensAsync(int numeroCompra)
    {
        await using var cmd = banco.Db.CreateCommand(
            "SELECT id_fornecedor FROM produtos_compras WHERE numero_compra = @n ORDER BY id_produto");
        cmd.Parameters.AddWithValue("@n", numeroCompra);
        var lista = new List<int>();
        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
            lista.Add(rd.GetInt32(0));
        return lista;
    }

    [SkippableFact]
    public async Task Incluir_grava_numero_cabecalho_e_itens_com_o_fornecedor()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var p1 = await Cenario.CriarProdutoAsync(banco.Db);
        var p2 = await Cenario.CriarProdutoAsync(banco.Db);

        var compra = Compra(fornecedor, "ABERTA", (p1, 2, 10), (p2, 1, 35.5m));
        compra.DataPrevisaoEntrega = DateTime.Today.AddDays(5);
        await Repo().InserirAsync(compra);

        Assert.True(compra.NumeroCompra > 0);
        var lida = (await Repo().ObterAsync(compra.NumeroCompra))!;
        Assert.Equal((fornecedor, "ABERTA", 55.5m, DateTime.Today.AddDays(5)),
            (lida.IdFornecedor, lida.Situacao, lida.ValorTotal, lida.DataPrevisaoEntrega));
        Assert.Equal(new[] { p1, p2 }.Order(), lida.Produtos.Select(p => p.IdProduto).Order());
        Assert.All(await FornecedoresDosItensAsync(compra.NumeroCompra), f => Assert.Equal(fornecedor, f));
    }

    [SkippableFact]
    public async Task Editar_troca_os_itens_e_mantem_o_fornecedor_neles()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var compra = await CriarCompraAsync(fornecedor);
        var outroProduto = await Cenario.CriarProdutoAsync(banco.Db);

        // Como a tela monta: itens sem IdFornecedor.
        var editada = Compra(fornecedor, "PARCIAL", (outroProduto, 4, 7.25m));
        editada.NumeroCompra = compra.NumeroCompra;
        await Repo().AtualizarAsync(editada);

        var lida = (await Repo().ObterAsync(compra.NumeroCompra))!;
        Assert.Equal("PARCIAL", lida.Situacao);
        var item = Assert.Single(lida.Produtos);
        Assert.Equal((outroProduto, 4m, 7.25m), (item.IdProduto, item.Quantidade, item.ValorUnitario));
        Assert.Equal([fornecedor], await FornecedoresDosItensAsync(compra.NumeroCompra));
    }

    [SkippableFact]
    public async Task Previsao_antes_da_compra_e_recusada_ao_incluir_e_ao_editar()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        const string mensagem = "A previsão de entrega não pode ser anterior à data da compra.";

        var nova = Compra(fornecedor);
        nova.DataPrevisaoEntrega = DateTime.Today.AddDays(-1);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Repo().InserirAsync(nova));
        Assert.Equal(mensagem, ex.Message);
        Assert.Empty(await Repo().ListarPorFornecedorAsync(fornecedor));

        var compra = await CriarCompraAsync(fornecedor);
        compra.DataPrevisaoEntrega = DateTime.Today.AddDays(-3);
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Repo().AtualizarAsync(compra));
        Assert.Equal(mensagem, ex.Message);
        Assert.Null((await Repo().ObterAsync(compra.NumeroCompra))!.DataPrevisaoEntrega);
    }

    [SkippableFact]
    public async Task Editar_ou_excluir_compra_inexistente_avisa()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var compra = Compra(fornecedor);
        compra.NumeroCompra = int.MaxValue;

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repo().AtualizarAsync(compra));
        Assert.Equal("Compra não encontrada.", ex.Message);
        ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repo().ExcluirAsync(int.MaxValue));
        Assert.Equal("Compra não encontrada.", ex.Message);
    }

    [SkippableFact]
    public async Task Pendentes_para_importar_sao_as_abertas_pendentes_e_parciais_do_fornecedor()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var outro = await Cenario.CriarFornecedorAsync(banco.Db);

        var aceitas = new List<int>();
        foreach (var situacao in new[] { "ABERTA", "PENDENTE", "PARCIAL" })
            aceitas.Add((await CriarCompraAsync(fornecedor, situacao)).NumeroCompra);
        await CriarCompraAsync(fornecedor, "RECEBIDA");
        await CriarCompraAsync(fornecedor, "CANCELADA");
        await CriarCompraAsync(outro, "ABERTA");

        var pendentes = (await Repo().ListarPendentesAsync(fornecedor)).Select(c => c.NumeroCompra).Order();
        Assert.Equal(aceitas.Order(), pendentes);
    }

    [SkippableFact]
    public async Task Nota_de_entrada_aceita_so_pedido_existente_do_mesmo_fornecedor()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var outro = await Cenario.CriarFornecedorAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);
        var pedido = await CriarCompraAsync(fornecedor);
        var pedidoDeOutro = await CriarCompraAsync(outro);

        var deOutro = Cenario.NotaEntrada("P" + Cenario.Sufixo()[..6], fornecedor, condicao, produto, 1, 10);
        deOutro.NumeroCompra = pedidoDeOutro.NumeroCompra;
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Notas().InserirAsync(deOutro));
        Assert.Equal("O pedido selecionado pertence a outro fornecedor. Selecione um pedido do fornecedor atual.", ex.Message);

        var inexistente = Cenario.NotaEntrada("P" + Cenario.Sufixo()[..6], fornecedor, condicao, produto, 1, 10);
        inexistente.NumeroCompra = int.MaxValue;
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Notas().InserirAsync(inexistente));
        Assert.Equal("Pedido de compra não encontrado.", ex.Message);

        var nota = Cenario.NotaEntrada("P" + Cenario.Sufixo()[..6], fornecedor, condicao, produto, 1, 10);
        nota.NumeroCompra = pedido.NumeroCompra;
        await Notas().InserirAsync(nota);
        var lida = (await Notas().ObterAsync(nota.Numero, nota.Modelo, nota.Serie, fornecedor))!;
        Assert.Equal(pedido.NumeroCompra, lida.NumeroCompra);

        // Trocar para o pedido de outro fornecedor ao editar também é recusado.
        nota.NumeroCompra = pedidoDeOutro.NumeroCompra;
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Notas().AtualizarAsync(nota));
        Assert.StartsWith("O pedido selecionado pertence a outro fornecedor.", ex.Message);
    }

    [SkippableFact]
    public async Task Excluir_apaga_os_itens_mas_nao_a_compra_usada_em_nota()
    {
        banco.Exigir();
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var livre = await CriarCompraAsync(fornecedor);
        await Repo().ExcluirAsync(livre.NumeroCompra);
        Assert.Null(await Repo().ObterAsync(livre.NumeroCompra));
        Assert.Empty(await FornecedoresDosItensAsync(livre.NumeroCompra));

        var usada = await CriarCompraAsync(fornecedor);
        var nota = Cenario.NotaEntrada("P" + Cenario.Sufixo()[..6], fornecedor,
            await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30)), await Cenario.CriarProdutoAsync(banco.Db), 1, 10);
        nota.NumeroCompra = usada.NumeroCompra;
        await Notas().InserirAsync(nota);

        var ex = await Assert.ThrowsAsync<PostgresException>(() => Repo().ExcluirAsync(usada.NumeroCompra));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);
        Assert.Single((await Repo().ObterAsync(usada.NumeroCompra))!.Produtos);
    }
}
