using SistemaKaneko.Data;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Baixa das contas geradas pelas notas: pagar (contas a pagar, nota de entrada) e receber (contas a
// receber, nota de saída). Só parcela PENDENTE é baixada, uma vez só, e o valor final é
// original - desconto + juros + multa, que tem de ser maior que zero.
[Collection(ColecaoBanco.Nome)]
public class ContasNotaTestes(BancoTeste banco)
{
    private ContaPagarRepository Pagar() => new(banco.Db, banco.Banco());
    private ContasReceberRepository Receber() => new(banco.Db, banco.Banco());

    // Nota de entrada de 100,00 (10 x 10,00) confirmada, à vista em 30 dias: uma parcela a pagar.
    private async Task<int> ContaAPagarAsync()
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        var notas = new NotaEntradaRepository(banco.Db, banco.Banco());
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 10.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);
        return fornecedor;
    }

    // Nota de saída de 100,00 (4 x 25,00) confirmada, em duas parcelas de 50,00.
    private async Task<(int Cliente, string Numero)> ContaAReceberAsync()
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var cliente = await Cenario.CriarClienteAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (50m, 0), (50m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        var entradas = new NotaEntradaRepository(banco.Db, banco.Banco());
        await entradas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await entradas.ConfirmarAsync("1", "55", "1", fornecedor);

        var saidas = new NotaSaidaRepository(banco.Db, banco.Banco());
        var nota = await saidas.InserirAsync(Cenario.NotaSaida(cliente, condicao, produto, 4, 25.00m));
        await saidas.ConfirmarAsync(nota.Numero, "55", "1", cliente);
        return (cliente, nota.Numero);
    }

    // ===== Contas a pagar =====

    [SkippableFact]
    public async Task Pagar_baixa_a_parcela_com_desconto_juros_e_multa()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync();
        var forma = await Cenario.CriarFormaPagamentoAsync(banco.Db);

        await Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, forma,
            valorDesconto: 5.00m, valorJuros: 2.50m, valorMulta: 1.25m);

        var conta = await Pagar().ObterAsync("1", "55", "1", fornecedor, 1);
        Assert.NotNull(conta);
        Assert.Equal("PAGA", conta.Situacao);
        Assert.Equal(98.75m, conta.ValorPago);      // 100,00 - 5,00 + 2,50 + 1,25
        Assert.Equal(98.75m, conta.ValorTotal);
        Assert.Equal(100.00m, conta.ValorOriginal);  // o original não muda
        Assert.Equal((5.00m, 2.50m, 1.25m), (conta.ValorDesconto, conta.ValorJuros, conta.ValorMulta));
        Assert.Equal(DateTime.Today, conta.DataPagamento);
        Assert.Equal(forma, conta.IdFormaPagamento);
    }

    [SkippableFact]
    public async Task Parcela_paga_nao_e_paga_de_novo()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync();
        await Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null, valorJuros: 10m));
        Assert.Equal("A conta a pagar não pode ser paga porque está com situação PAGA.", ex.Message);

        Assert.Equal(100.00m, (await Pagar().ObterAsync("1", "55", "1", fornecedor, 1))!.ValorPago);
    }

    [SkippableFact]
    public async Task Parcela_de_nota_cancelada_nao_e_paga()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync();
        await new NotaEntradaRepository(banco.Db, banco.Banco()).CancelarAsync("1", "55", "1", fornecedor, "Teste");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null));
        Assert.Equal("A conta a pagar não pode ser paga porque está com situação CANCELADA.", ex.Message);
    }

    [SkippableFact]
    public async Task Pagar_recusa_dados_invalidos_e_nao_muda_a_parcela()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync();
        var contas = Pagar();

        Assert.Equal("A data do pagamento é obrigatória.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 1, null, null))).Message);

        Assert.Equal("Desconto, juros e multa não podem ser negativos.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null, valorJuros: -1m))).Message);

        Assert.Equal("O valor final do pagamento deve ser maior que zero.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null, valorDesconto: 100m))).Message);

        Assert.Equal("Conta a pagar não encontrada.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 2, DateTime.Today, null))).Message);

        var conta = await contas.ObterAsync("1", "55", "1", fornecedor, 1);
        Assert.Equal(("PENDENTE", 0m), (conta!.Situacao, conta.ValorPago));
    }

    // ===== Contas a receber =====

    [SkippableFact]
    public async Task Receber_baixa_so_a_parcela_informada()
    {
        banco.Exigir();
        var (cliente, numero) = await ContaAReceberAsync();
        var forma = await Cenario.CriarFormaPagamentoAsync(banco.Db);

        await Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, forma, valorDesconto: 2.00m);

        var contas = (await Receber().ListarPorNotaAsync(numero, "55", "1", cliente)).OrderBy(c => c.NumeroParcela).ToList();
        Assert.Equal(["RECEBIDO", "PENDENTE"], contas.Select(c => c.Situacao));
        Assert.Equal(48.00m, contas[0].ValorRecebido);  // 50,00 - 2,00
        Assert.Equal(DateTime.Today, contas[0].DataRecebimento);
        Assert.Equal(0m, contas[1].ValorRecebido);
    }

    [SkippableFact]
    public async Task Parcela_recebida_nao_e_recebida_de_novo_e_impede_cancelar_a_nota()
    {
        banco.Exigir();
        var (cliente, numero) = await ContaAReceberAsync();
        await Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, null));
        Assert.StartsWith("A conta a receber não pode ser recebida porque está com situação", ex.Message);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new NotaSaidaRepository(banco.Db, banco.Banco()).CancelarAsync(numero, "55", "1", cliente, "Teste"));

        var contas = await Receber().ListarPorNotaAsync(numero, "55", "1", cliente);
        Assert.Equal(1, contas.Count(c => c.Situacao == "PENDENTE"));
    }

    [SkippableFact]
    public async Task Receber_recusa_valor_final_zero()
    {
        banco.Exigir();
        var (cliente, numero) = await ContaAReceberAsync();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, null, valorDesconto: 50m));
        Assert.Equal("O valor final do recebimento deve ser maior que zero.", ex.Message);
    }
}
