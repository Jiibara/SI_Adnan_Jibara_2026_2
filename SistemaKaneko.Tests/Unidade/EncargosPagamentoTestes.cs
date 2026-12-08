using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Desconto, juros e multa do pagamento da conta avulsa (Utils/EncargosPagamento, UC304), sem banco.
public class EncargosPagamentoTestes
{
    private static readonly DateTime Vencimento = new(2026, 3, 10);

    private static EncargosPagamento.Resultado Pagar(DateTime pagamento, decimal valor = 1000m) =>
        EncargosPagamento.Calcular(valor, Vencimento, pagamento,
            percentualJuros: 3m, percentualMulta: 2m, percentualDesconto: 5m);

    [Fact]
    public void Pago_ate_o_vencimento_tem_desconto_e_nada_mais()
    {
        var r = Pagar(Vencimento);

        Assert.Equal(50m, r.Desconto);
        Assert.Equal(0m, r.Juros);
        Assert.Equal(0m, r.Multa);
        Assert.Equal(950m, r.Total);
        Assert.Equal(0, r.DiasAtraso);
    }

    [Fact]
    public void Pago_antes_do_vencimento_tambem_tem_desconto()
    {
        Assert.Equal(950m, Pagar(Vencimento.AddDays(-7)).Total);
    }

    [Fact]
    public void Atrasado_paga_multa_e_juros_proporcionais_aos_dias()
    {
        // 15 dias: multa 2% = 20,00; juros 3% ao mês × 15/30 = 15,00.
        var r = Pagar(Vencimento.AddDays(15));

        Assert.Equal(0m, r.Desconto);
        Assert.Equal(20m, r.Multa);
        Assert.Equal(15m, r.Juros);
        Assert.Equal(1035m, r.Total);
        Assert.Equal(15, r.DiasAtraso);
    }

    [Fact]
    public void Um_dia_de_atraso_ja_tira_o_desconto()
    {
        var r = Pagar(Vencimento.AddDays(1));

        Assert.Equal(0m, r.Desconto);
        Assert.Equal(1m, r.Juros);      // 1000 × 3% ÷ 30
        Assert.Equal(1021m, r.Total);
    }

    [Fact]
    public void Hora_do_dia_nao_conta_como_atraso()
    {
        Assert.Equal(0, Pagar(Vencimento.AddHours(23)).DiasAtraso);
    }

    [Fact]
    public void Valores_sao_arredondados_no_centavo_comercial()
    {
        // 33,33 × 3% × 1/30 = 0,03333 → 0,03; multa 33,33 × 2% = 0,6666 → 0,67.
        var r = Pagar(Vencimento.AddDays(1), valor: 33.33m);

        Assert.Equal(0.03m, r.Juros);
        Assert.Equal(0.67m, r.Multa);
        Assert.Equal(34.03m, r.Total);
    }

    [Fact]
    public void Sem_percentuais_o_total_e_o_valor_original()
    {
        var r = EncargosPagamento.Calcular(200m, Vencimento, Vencimento.AddDays(40), 0, 0, 0);

        Assert.Equal(200m, r.Total);
    }
}
