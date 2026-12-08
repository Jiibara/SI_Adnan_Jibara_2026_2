using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Contas a pagar avulsas (sem nota de entrada): nascem PENDENTE e sem pagamento, todas as parcelas são
// gravadas juntas ou nenhuma, só PagarAsync registra pagamento (desconto em dia; multa + juros por dia de
// atraso) e conta paga não é editada, excluída nem cancelada.
[Collection(ColecaoBanco.Nome)]
public class ContasPagarAvulsaTestes(BancoTeste banco)
{
    private ContaPagarAvulsaRepository Contas() => new(banco.Db, banco.Banco());

    private record Cadastros(int Fornecedor, int Condicao, int Forma);

    private async Task<Cadastros> CadastrosAsync() => new(
        await Cenario.CriarFornecedorAsync(banco.Db),
        await Cenario.CriarCondicaoAsync(banco.Db, (50m, 30), (50m, 60)),
        await Cenario.CriarFormaPagamentoAsync(banco.Db));

    private static ContasPagarAvulsa Parcela(Cadastros c, int numero, int total, decimal valor,
        DateTime emissao, DateTime vencimento, decimal juros = 0, decimal multa = 0, decimal desconto = 0) => new()
    {
        NotaNumero = "AV1",
        NotaModelo = "99",
        NotaSerie = "1",
        IdFornecedor = c.Fornecedor,
        IdCondicaoPagamento = c.Condicao,
        IdFormaPagamento = c.Forma,
        NumeroParcela = numero,
        TotalParcelas = total,
        ValorOriginal = valor,
        PercentualJuros = juros,
        PercentualMulta = multa,
        PercentualDesconto = desconto,
        DataEmissao = emissao,
        DataVencimento = vencimento
    };

    private Task<ContasPagarAvulsa?> ObterAsync(Cadastros c, int parcela) =>
        Contas().ObterAsync("AV1", "99", "1", c.Fornecedor, parcela);

    private Task<ContasPagarAvulsa> PagarAsync(Cadastros c, int parcela, DateTime data) =>
        Contas().PagarAsync("AV1", "99", "1", c.Fornecedor, parcela, data, c.Forma);

    [SkippableFact]
    public async Task Parcelas_nascem_pendentes_sem_pagamento_mesmo_que_o_objeto_diga_outra_coisa()
    {
        banco.Exigir();
        var c = await CadastrosAsync();

        var p1 = Parcela(c, 1, 2, 60m, DateTime.Today, DateTime.Today.AddDays(30));
        p1.Situacao = "PAGA";
        p1.ValorPago = 60m;
        p1.DataPagamento = DateTime.Today;

        await Contas().InserirVariasAsync([p1, Parcela(c, 2, 2, 40m, DateTime.Today, DateTime.Today.AddDays(60))]);

        var gravadas = await Contas().ListarPorFornecedorAsync(c.Fornecedor);
        Assert.Equal(2, gravadas.Count);
        Assert.All(gravadas, g =>
        {
            Assert.Equal("PENDENTE", g.Situacao);
            Assert.Equal(0m, g.ValorPago);
            Assert.Null(g.DataPagamento);
            Assert.Equal(g.ValorOriginal, g.ValorTotal);
        });
        Assert.Equal(100m, gravadas.Sum(g => g.ValorOriginal));
    }

    [SkippableFact]
    public async Task Com_uma_parcela_ja_existente_nenhuma_e_gravada()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirAsync(Parcela(c, 1, 2, 50m, DateTime.Today, DateTime.Today.AddDays(30)));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Contas().InserirVariasAsync([
            Parcela(c, 2, 2, 50m, DateTime.Today, DateTime.Today.AddDays(60)),
            Parcela(c, 1, 2, 50m, DateTime.Today, DateTime.Today.AddDays(30))]));
        Assert.Equal("A parcela 1 desta conta a pagar avulsa já está cadastrada.", ex.Message);

        Assert.Null(await ObterAsync(c, 2));  // a 2 entrou antes da 1 dar erro e foi desfeita
    }

    [SkippableFact]
    public async Task Recusa_parcelas_repetidas_ou_de_notas_diferentes()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        var hoje = DateTime.Today;

        Assert.Equal("Há parcelas com o mesmo número.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => Contas().InserirVariasAsync([Parcela(c, 1, 2, 50m, hoje, hoje), Parcela(c, 1, 2, 50m, hoje, hoje)]))).Message);

        var outraNota = Parcela(c, 2, 2, 50m, hoje, hoje);
        outraNota.NotaNumero = "AV2";
        Assert.Equal("Todas as parcelas devem pertencer à mesma nota e fornecedor.", (await Assert.ThrowsAsync<InvalidOperationException>(
            () => Contas().InserirVariasAsync([Parcela(c, 1, 2, 50m, hoje, hoje), outraNota]))).Message);

        Assert.Empty(await Contas().ListarPorFornecedorAsync(c.Fornecedor));
    }

    [SkippableFact]
    public async Task Pagar_em_dia_aplica_o_desconto()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirAsync(Parcela(c, 1, 1, 200m, DateTime.Today.AddDays(-5), DateTime.Today, desconto: 2.5m));

        var paga = await PagarAsync(c, 1, DateTime.Today);

        Assert.Equal(("PAGA", 5.00m, 0m, 0m, 195.00m), (paga.Situacao, paga.ValorDesconto, paga.ValorJuros, paga.ValorMulta, paga.ValorPago));
        var gravada = await ObterAsync(c, 1);
        Assert.Equal((195.00m, 195.00m, DateTime.Today), (gravada!.ValorPago, gravada.ValorTotal, gravada.DataPagamento));
    }

    [SkippableFact]
    public async Task Pagar_atrasado_cobra_multa_e_juros_proporcionais_aos_dias()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        // Venceu há 15 dias. Multa 2% = 2,00; juros 3% ao mês por 15 dias = 100 x 3% x 15/30 = 1,50; sem desconto.
        await Contas().InserirAsync(Parcela(c, 1, 1, 100m, DateTime.Today.AddDays(-45), DateTime.Today.AddDays(-15),
            juros: 3m, multa: 2m, desconto: 10m));

        var paga = await PagarAsync(c, 1, DateTime.Today);

        Assert.Equal((0m, 1.50m, 2.00m, 103.50m), (paga.ValorDesconto, paga.ValorJuros, paga.ValorMulta, paga.ValorPago));
    }

    [SkippableFact]
    public async Task Pagar_recusa_parcela_ja_paga_data_futura_ou_anterior_a_emissao_e_sem_forma()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirVariasAsync([
            Parcela(c, 1, 2, 50m, DateTime.Today.AddDays(-10), DateTime.Today),
            Parcela(c, 2, 2, 50m, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(30))]);
        await PagarAsync(c, 1, DateTime.Today);

        async Task<string> Erro(Func<Task> acao) => (await Assert.ThrowsAsync<InvalidOperationException>(acao)).Message;

        Assert.Equal("Esta parcela já foi paga.", await Erro(() => PagarAsync(c, 1, DateTime.Today)));
        Assert.Equal("A data de pagamento não pode ser futura.", await Erro(() => PagarAsync(c, 2, DateTime.Today.AddDays(1))));
        Assert.Equal("A data de pagamento não pode ser anterior à data de emissão.", await Erro(() => PagarAsync(c, 2, DateTime.Today.AddDays(-11))));
        Assert.Equal("Informe a forma de pagamento.", await Erro(
            () => Contas().PagarAsync("AV1", "99", "1", c.Fornecedor, 2, DateTime.Today, null)));

        Assert.Equal("PENDENTE", (await ObterAsync(c, 2))!.Situacao);
    }

    [SkippableFact]
    public async Task Parcela_paga_nao_e_editada_nem_excluida_e_impede_cancelar_a_conta()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirVariasAsync([
            Parcela(c, 1, 2, 50m, DateTime.Today, DateTime.Today),
            Parcela(c, 2, 2, 50m, DateTime.Today, DateTime.Today.AddDays(30))]);
        await PagarAsync(c, 1, DateTime.Today);

        var edicao = Parcela(c, 1, 2, 80m, DateTime.Today, DateTime.Today);
        Assert.Equal("Uma conta com pagamento registrado não pode ser editada.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => Contas().AtualizarAsync(edicao))).Message);

        Assert.Equal("Uma conta com pagamento registrado não pode ser excluída.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => Contas().ExcluirAsync("AV1", "99", "1", c.Fornecedor, 1))).Message);

        Assert.Equal("Não é possível cancelar: existe parcela paga nesta conta.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => Contas().CancelarAsync("AV1", "99", "1", c.Fornecedor))).Message);

        Assert.Equal(50m, (await ObterAsync(c, 1))!.ValorOriginal);
        Assert.Equal("PENDENTE", (await ObterAsync(c, 2))!.Situacao);
    }

    [SkippableFact]
    public async Task Cancelar_cancela_todas_as_parcelas_e_cancelada_nao_e_paga_nem_cancelada_de_novo()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirVariasAsync([
            Parcela(c, 1, 2, 50m, DateTime.Today, DateTime.Today),
            Parcela(c, 2, 2, 50m, DateTime.Today, DateTime.Today.AddDays(30))]);

        await Contas().CancelarAsync("AV1", "99", "1", c.Fornecedor);

        Assert.All(await Contas().ListarPorFornecedorAsync(c.Fornecedor), g => Assert.Equal("CANCELADA", g.Situacao));
        Assert.Equal("Uma parcela cancelada não pode ser paga.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => PagarAsync(c, 1, DateTime.Today))).Message);
        Assert.Equal("Esta conta já está cancelada.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => Contas().CancelarAsync("AV1", "99", "1", c.Fornecedor))).Message);
    }

    [SkippableFact]
    public async Task Editar_parcela_pendente_muda_so_os_dados_planejados()
    {
        banco.Exigir();
        var c = await CadastrosAsync();
        await Contas().InserirAsync(Parcela(c, 1, 1, 50m, DateTime.Today, DateTime.Today.AddDays(10)));

        var edicao = Parcela(c, 1, 1, 75.555m, DateTime.Today, DateTime.Today.AddDays(20));
        edicao.Situacao = "PAGA";
        edicao.ValorPago = 75m;
        await Contas().AtualizarAsync(edicao);

        var gravada = await ObterAsync(c, 1);
        Assert.Equal((75.56m, 75.56m), (gravada!.ValorOriginal, gravada.ValorTotal));  // arredondamento comercial
        Assert.Equal(DateTime.Today.AddDays(20), gravada.DataVencimento);
        Assert.Equal(("PENDENTE", 0m), (gravada.Situacao, gravada.ValorPago));
    }
}
