using SistemaKaneko.Models;
using SistemaKaneko.Telas;

namespace SistemaKaneko.Tests.Unidade;

// Regras da tela de contas avulsas que saíram dela: situação exibida, geração e conferência das parcelas.
public class ContaAvulsaTestes
{
    private static readonly DateTime Hoje = new(2026, 12, 9);

    [Theory]
    [InlineData("PENDENTE", 0, 0, "PENDENTE")]
    [InlineData("PENDENTE", 0, -1, "VENCIDA")]
    [InlineData("PENDENTE", 40, -1, "PARCIAL")]
    [InlineData("PENDENTE", 100, 5, "PAGA")]
    [InlineData("CANCELADA", 0, -10, "CANCELADA")]
    public void Situacao_exibida(string gravada, decimal pago, int diasParaVencer, string esperada)
    {
        var conta = new ContasPagarAvulsa { Situacao = gravada, ValorOriginal = 100m, ValorPago = pago, DataVencimento = Hoje.AddDays(diasParaVencer) };

        Assert.Equal(esperada, ContaAvulsa.Situacao(conta, Hoje));
    }

    [Fact]
    public void Gera_parcelas_pela_condicao_com_a_ultima_fechando_o_total()
    {
        var (parcelas, erro) = ContaAvulsa.GerarParcelas(100m, Hoje,
        [
            new(2, 33.33m, 60, 7),
            new(1, 33.33m, 30, 7),
            new(3, 33.34m, 90, 8)
        ]);

        Assert.Null(erro);
        Assert.Equal([1, 2, 3], parcelas.Select(p => p.NumeroParcela));
        Assert.Equal([33.33m, 33.33m, 33.34m], parcelas.Select(p => p.Valor));
        Assert.Equal([Hoje.AddDays(30), Hoje.AddDays(60), Hoje.AddDays(90)], parcelas.Select(p => p.DataVencimento));
        Assert.Equal(8, parcelas[2].IdFormaPagamento);
    }

    [Fact]
    public void Condicao_invalida_nao_gera_parcelas()
    {
        Assert.Equal("A condição de pagamento não possui parcelas cadastradas.", ContaAvulsa.GerarParcelas(100m, Hoje, []).Erro);
        Assert.Equal("A soma dos percentuais da condição de pagamento deve ser 100%.",
            ContaAvulsa.GerarParcelas(100m, Hoje, [new(1, 60m, 0, 1), new(2, 30m, 30, 1)]).Erro);
        Assert.Equal("O valor original é insuficiente para gerar parcelas de pelo menos R$ 0,01.",
            ContaAvulsa.GerarParcelas(0.01m, Hoje, [new(1, 50m, 0, 1), new(2, 50m, 30, 1)]).Erro);
    }

    [Fact]
    public void Parcelas_ajustadas_sao_conferidas_antes_de_gravar()
    {
        ParcelaAvulsa Parcela(decimal valor, int dias = 30, int? forma = 1) =>
            new() { NumeroParcela = 1, Valor = valor, DataVencimento = Hoje.AddDays(dias), IdFormaPagamento = forma };

        Assert.Null(ContaAvulsa.ValidarParcelas([Parcela(60m), Parcela(40m)], 100m, Hoje));
        Assert.Equal("A soma das parcelas deve ser exatamente igual ao valor original.",
            ContaAvulsa.ValidarParcelas([Parcela(60m), Parcela(30m)], 100m, Hoje));
        Assert.Equal("Selecione a forma de pagamento de todas as parcelas.",
            ContaAvulsa.ValidarParcelas([Parcela(100m, forma: null)], 100m, Hoje));
        Assert.Equal("Nenhum vencimento pode ser anterior à data de emissão.",
            ContaAvulsa.ValidarParcelas([Parcela(100m, dias: -1)], 100m, Hoje));
        Assert.Equal("Os valores das parcelas devem ter no máximo duas casas decimais.",
            ContaAvulsa.ValidarParcelas([Parcela(99.995m), Parcela(0.005m)], 100m, Hoje));
    }

    [Fact]
    public void Filtro_por_texto_fornecedor_situacao_e_vencimento()
    {
        var conta = new ContasPagarAvulsa { NotaNumero = "123", IdFornecedor = 5, DataVencimento = Hoje };
        var filtro = new FiltroContaAvulsa { Texto = "123", Fornecedor = "5", Situacao = "PENDENTE", VencimentoInicial = Hoje, VencimentoFinal = Hoje };

        Assert.True(filtro.Ativo);
        Assert.True(filtro.Aceita(conta, "PENDENTE"));
        Assert.False(filtro.Aceita(conta, "PAGA"));

        filtro.Limpar();
        Assert.False(filtro.Ativo);
    }
}
