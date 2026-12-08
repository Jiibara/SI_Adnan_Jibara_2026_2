using SistemaKaneko.Data;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Nota de saída de produtos: confirmar baixa o estoque (sem permitir saldo negativo), mantém o custo médio
// e gera as contas a receber; cancelar devolve o estoque.
[Collection(ColecaoBanco.Nome)]
public class NotaSaidaTestes(BancoTeste banco)
{
    private NotaSaidaRepository Notas() => new(banco.Db, banco.Banco());

    // Produto com 10 unidades em estoque a custo 5,00 (via nota de entrada confirmada).
    private async Task<(int Cliente, int Condicao, int Produto)> CenarioComEstoqueAsync()
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var cliente = await Cenario.CriarClienteAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (50m, 0), (50m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        var entradas = new NotaEntradaRepository(banco.Db, banco.Banco());
        await entradas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await entradas.ConfirmarAsync("1", "55", "1", fornecedor);

        return (cliente, condicao, produto);
    }

    [SkippableFact]
    public async Task Confirmar_baixa_estoque_mantem_custo_e_gera_contas_a_receber()
    {
        banco.Exigir();
        var (cliente, condicao, produto) = await CenarioComEstoqueAsync();
        var notas = Notas();

        var nota = await notas.InserirAsync(Cenario.NotaSaida(cliente, condicao, produto, 4, 12.50m));
        Assert.Matches("^[0-9]+$", nota.Numero);  // número gerado ao gravar

        await notas.ConfirmarAsync(nota.Numero, "55", "1", cliente);

        Assert.Equal((6m, 5m), await Cenario.EstoqueAsync(banco.Db, produto));

        var contas = await new ContasReceberRepository(banco.Db, banco.Banco())
            .ListarPorNotaAsync(nota.Numero, "55", "1", cliente);
        Assert.Equal(2, contas.Count);
        Assert.Equal(50.00m, contas.Sum(c => c.ValorOriginal));
        Assert.All(contas, c => Assert.Equal("PENDENTE", c.Situacao));
    }

    [SkippableFact]
    public async Task Nao_confirma_sem_saldo_e_nao_deixa_estoque_negativo()
    {
        banco.Exigir();
        var (cliente, condicao, produto) = await CenarioComEstoqueAsync();
        var notas = Notas();
        var nota = await notas.InserirAsync(Cenario.NotaSaida(cliente, condicao, produto, 11, 12.50m));

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => notas.ConfirmarAsync(nota.Numero, "55", "1", cliente));

        Assert.StartsWith($"Saldo insuficiente do produto {produto}", erro.Message);
        Assert.Equal(10m, (await Cenario.EstoqueAsync(banco.Db, produto)).Saldo);
    }

    [SkippableFact]
    public async Task Cancelar_nota_confirmada_devolve_o_estoque()
    {
        banco.Exigir();
        var (cliente, condicao, produto) = await CenarioComEstoqueAsync();
        var notas = Notas();
        var nota = await notas.InserirAsync(Cenario.NotaSaida(cliente, condicao, produto, 4, 12.50m));
        await notas.ConfirmarAsync(nota.Numero, "55", "1", cliente);

        await notas.CancelarAsync(nota.Numero, "55", "1", cliente, "Venda desfeita");

        Assert.Equal((10m, 5m), await Cenario.EstoqueAsync(banco.Db, produto));
        var contas = await new ContasReceberRepository(banco.Db, banco.Banco())
            .ListarPorNotaAsync(nota.Numero, "55", "1", cliente);
        Assert.All(contas, c => Assert.Equal("CANCELADA", c.Situacao));
    }

    [SkippableFact]
    public async Task Nota_sem_produtos_nao_e_gravada()
    {
        banco.Exigir();
        var nota = Cenario.NotaSaida(1, 1, 1, 1, 1m);
        nota.Produtos.Clear();

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => Notas().InserirAsync(nota));

        Assert.Equal("Adicione ao menos um produto.", erro.Message);
    }
}
