using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Nota de entrada: confirmar soma estoque, recalcula o custo médio e gera as contas a pagar;
// cancelar desfaz tudo, desde que nenhuma parcela tenha sido paga.
[Collection(ColecaoBanco.Nome)]
public class NotaEntradaTestes(BancoTeste banco)
{
    private NotaEntradaRepository Notas() => new(banco.Db, banco.Banco());

    private async Task<(int Fornecedor, int Condicao, int Produto)> CadastrosAsync()
    {
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (33.33m, 30), (33.33m, 60), (33.34m, 90));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);
        return (fornecedor, condicao, produto);
    }

    private async Task<List<ContasPagar>> ContasAsync(string numero, int idFornecedor) =>
        await new ContaPagarRepository(banco.Db, banco.Banco()).ListarPorNotaAsync(numero, "55", "1", idFornecedor);

    [SkippableFact]
    public async Task Confirmar_soma_estoque_define_custo_e_gera_parcelas()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();

        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);

        Assert.Equal("CONFERIDA", await Cenario.SituacaoNotaEntradaAsync(banco.Db, "1", fornecedor));

        var (saldo, custo) = await Cenario.EstoqueAsync(banco.Db, produto);
        Assert.Equal(10m, saldo);
        Assert.Equal(5m, custo);

        // 50,00 em 33,33% / 33,33% / 33,34%: arredonda para baixo e a última (34%) fecha o total.
        var contas = (await ContasAsync("1", fornecedor)).OrderBy(c => c.NumeroParcela).ToList();
        Assert.Equal([16.66m, 16.66m, 16.68m], contas.Select(c => c.ValorOriginal));
        Assert.Equal(50.00m, contas.Sum(c => c.ValorOriginal));
        Assert.All(contas, c => Assert.Equal("PENDENTE", c.Situacao));
        Assert.Equal(
            [DateTime.Today.AddDays(30), DateTime.Today.AddDays(60), DateTime.Today.AddDays(90)],
            contas.Select(c => c.DataVencimento.Date));
    }

    [SkippableFact]
    public async Task Segunda_entrada_recalcula_o_custo_medio_ponderado()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();

        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);
        await notas.InserirAsync(Cenario.NotaEntrada("2", fornecedor, condicao, produto, 30, 7.00m));
        await notas.ConfirmarAsync("2", "55", "1", fornecedor);

        // (10 x 5,00 + 30 x 7,00) / 40 = 6,50
        var (saldo, custo) = await Cenario.EstoqueAsync(banco.Db, produto);
        Assert.Equal(40m, saldo);
        Assert.Equal(6.5m, custo);
    }

    [SkippableFact]
    public async Task Nota_ja_confirmada_nao_pode_ser_confirmada_de_novo()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 1, 10m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => notas.ConfirmarAsync("1", "55", "1", fornecedor));

        Assert.Equal("A nota não pode ser confirmada porque está com situação CONFERIDA.", erro.Message);
        Assert.Equal(1m, (await Cenario.EstoqueAsync(banco.Db, produto)).Saldo);
    }

    [SkippableFact]
    public async Task Cancelar_nota_confirmada_desfaz_estoque_e_cancela_as_contas()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);

        await notas.CancelarAsync("1", "55", "1", fornecedor, "Lançada em duplicidade");

        Assert.Equal("CANCELADA", await Cenario.SituacaoNotaEntradaAsync(banco.Db, "1", fornecedor));
        Assert.Equal((0m, 0m), await Cenario.EstoqueAsync(banco.Db, produto));
        Assert.All(await ContasAsync("1", fornecedor), c => Assert.Equal("CANCELADA", c.Situacao));
    }

    [SkippableFact]
    public async Task Nao_cancela_nota_com_parcela_paga()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);

        var forma = (await ContasAsync("1", fornecedor)).First().IdFormaPagamento;
        await new ContaPagarRepository(banco.Db, banco.Banco())
            .PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, forma);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => notas.CancelarAsync("1", "55", "1", fornecedor, "Teste"));

        Assert.Equal("Há contas a pagar já baixadas para esta nota. Estorne os pagamentos antes de cancelar.", erro.Message);
        Assert.Equal("CONFERIDA", await Cenario.SituacaoNotaEntradaAsync(banco.Db, "1", fornecedor));
        Assert.Equal(10m, (await Cenario.EstoqueAsync(banco.Db, produto)).Saldo);
    }

    [SkippableFact]
    public async Task Nao_desfaz_estoque_quando_ha_movimento_posterior_do_produto()
    {
        banco.Exigir();
        var (fornecedor, condicao, produto) = await CadastrosAsync();
        var notas = Notas();
        await notas.InserirAsync(Cenario.NotaEntrada("1", fornecedor, condicao, produto, 10, 5.00m));
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);
        await notas.InserirAsync(Cenario.NotaEntrada("2", fornecedor, condicao, produto, 5, 6.00m));
        await notas.ConfirmarAsync("2", "55", "1", fornecedor);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => notas.CancelarAsync("1", "55", "1", fornecedor, "Teste"));

        Assert.StartsWith($"Não é possível desfazer o estoque do produto {produto}", erro.Message);
        Assert.Equal(15m, (await Cenario.EstoqueAsync(banco.Db, produto)).Saldo);
    }

    [SkippableFact]
    public async Task Cancelar_exige_motivo()
    {
        banco.Exigir();
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Notas().CancelarAsync("1", "55", "1", 1, "  "));

        Assert.Equal("O motivo do cancelamento é obrigatório.", erro.Message);
    }

    [SkippableFact]
    public async Task Nota_sem_condicao_de_pagamento_nao_e_confirmada_e_nada_muda()
    {
        banco.Exigir();
        var (fornecedor, _, produto) = await CadastrosAsync();
        var notas = Notas();
        var nota = Cenario.NotaEntrada("1", fornecedor, 0, produto, 10, 5.00m);
        nota.IdCondicaoPagamento = null;
        await notas.InserirAsync(nota);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => notas.ConfirmarAsync("1", "55", "1", fornecedor));

        // Tudo roda numa transação: o estoque somado antes do erro é desfeito.
        Assert.Equal("A nota de entrada não possui uma condição de pagamento.", erro.Message);
        Assert.Equal("PENDENTE", await Cenario.SituacaoNotaEntradaAsync(banco.Db, "1", fornecedor));
        Assert.Equal((0m, 0m), await Cenario.EstoqueAsync(banco.Db, produto));
    }
}
