using SistemaKaneko.Data;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Baixa das contas geradas pelas notas: pagar (contas a pagar, nota de entrada) e receber (contas a
// receber, nota de saída). Só parcela PENDENTE é baixada, uma vez só. Desconto, juros e multa são
// calculados pelo sistema com os percentuais da condição (desconto até o vencimento; depois, multa e
// juros ao mês × dias ÷ 30), e o valor final tem de ser maior que zero.
[Collection(ColecaoBanco.Nome)]
public class ContasNotaTestes(BancoTeste banco)
{
    private ContaPagarRepository Pagar() => new(banco.Db, banco.Banco());
    private ContasReceberRepository Receber() => new(banco.Db, banco.Banco());

    // Nota de entrada de 100,00 (10 x 10,00) confirmada, emitida hoje, em uma parcela que vence em 30 dias.
    private async Task<int> ContaAPagarAsync(decimal juros = 0, decimal multa = 0, decimal desconto = 0)
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        await Cenario.DefinirEncargosAsync(banco.Db, condicao, juros, multa, desconto);
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        var notas = new NotaEntradaRepository(banco.Db, banco.Banco());
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 10.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);
        return fornecedor;
    }

    // Nota de saída de 100,00 (4 x 25,00) confirmada, em duas parcelas de 50,00 (hoje e em 30 dias).
    private async Task<(int Cliente, string Numero)> ContaAReceberAsync(decimal desconto = 0)
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var cliente = await Cenario.CriarClienteAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (50m, 0), (50m, 30));
        await Cenario.DefinirEncargosAsync(banco.Db, condicao, 0, 0, desconto);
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
    public async Task Pagar_em_dia_aplica_o_desconto_da_condicao()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync(juros: 3m, multa: 2m, desconto: 5m);
        var forma = await Cenario.CriarFormaPagamentoAsync(banco.Db);

        await Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, forma);

        var conta = await Pagar().ObterAsync("1", "55", "1", fornecedor, 1);
        Assert.NotNull(conta);
        Assert.Equal("PAGA", conta.Situacao);
        Assert.Equal(95.00m, conta.ValorPago);      // 100,00 - 5% de desconto
        Assert.Equal(95.00m, conta.ValorTotal);
        Assert.Equal(100.00m, conta.ValorOriginal);  // o original não muda
        Assert.Equal((5.00m, 0m, 0m), (conta.ValorDesconto, conta.ValorJuros, conta.ValorMulta));
        Assert.Equal(DateTime.Today, conta.DataPagamento);
        Assert.Equal(forma, conta.IdFormaPagamento);
    }

    [SkippableFact]
    public async Task Pagar_com_atraso_cobra_multa_e_juros_proporcionais()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync(juros: 3m, multa: 2m, desconto: 5m);
        var vencimento = DateTime.Today.AddDays(30);

        await Pagar().PagarAsync("1", "55", "1", fornecedor, 1, vencimento.AddDays(15), null);

        var conta = await Pagar().ObterAsync("1", "55", "1", fornecedor, 1);
        // Multa 2% = 2,00; juros 3% ao mês × 15/30 = 1,50; sem desconto.
        Assert.Equal((0m, 1.50m, 2.00m), (conta!.ValorDesconto, conta.ValorJuros, conta.ValorMulta));
        Assert.Equal(103.50m, conta.ValorPago);
    }

    [SkippableFact]
    public async Task Parcela_paga_nao_e_paga_de_novo()
    {
        banco.Exigir();
        var fornecedor = await ContaAPagarAsync();
        await Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Pagar().PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null));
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
        var fornecedor = await ContaAPagarAsync(desconto: 100m);
        var contas = Pagar();

        Assert.Equal("A data do pagamento é obrigatória.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 1, null, null))).Message);

        // Desconto de 100% em dia zera o valor.
        Assert.Equal("O valor final do pagamento deve ser maior que zero.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => contas.PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, null))).Message);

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
        var (cliente, numero) = await ContaAReceberAsync(desconto: 4m);
        var forma = await Cenario.CriarFormaPagamentoAsync(banco.Db);

        await Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, forma);

        var contas = (await Receber().ListarPorNotaAsync(numero, "55", "1", cliente)).OrderBy(c => c.NumeroParcela).ToList();
        Assert.Equal(["RECEBIDO", "PENDENTE"], contas.Select(c => c.Situacao));
        Assert.Equal(48.00m, contas[0].ValorRecebido);  // 50,00 - 4% de desconto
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
        var (cliente, numero) = await ContaAReceberAsync(desconto: 100m);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today, null));
        Assert.Equal("O valor final do recebimento deve ser maior que zero.", ex.Message);
    }

    [SkippableFact]
    public async Task Receber_com_atraso_cobra_multa_e_juros()
    {
        banco.Exigir();
        var (cliente, numero) = await ContaAReceberAsync();
        // Os percentuais ficam gravados na parcela: aqui, juros 6% ao mês e multa 2% na parcela que vence hoje.
        await using (var cmd = banco.Db.CreateCommand("""
            UPDATE contas_receber SET percentual_juros = 6, percentual_multa = 2
             WHERE nota_numero = @numero AND nota_modelo = '55' AND nota_serie = '1'
               AND id_cliente = @cliente AND numero_parcela = 1
            """))
        {
            cmd.Parameters.AddWithValue("@numero", numero);
            cmd.Parameters.AddWithValue("@cliente", cliente);
            await cmd.ExecuteNonQueryAsync();
        }

        await Receber().ReceberAsync(numero, "55", "1", cliente, 1, DateTime.Today.AddDays(10), null);

        var conta = (await Receber().ListarPorNotaAsync(numero, "55", "1", cliente)).Single(c => c.NumeroParcela == 1);
        // Multa 2% de 50,00 = 1,00; juros 6% × 10/30 = 1,00.
        Assert.Equal((1.00m, 1.00m), (conta.ValorJuros, conta.ValorMulta));
        Assert.Equal(52.00m, conta.ValorRecebido);
    }
}
