namespace SistemaKaneko.Utils;

// Desconto, juros e multa do pagamento de uma conta avulsa (UC304), pelos percentuais da condição:
//   - pago até o vencimento: desconto = valor × % desconto;
//   - pago depois: multa = valor × % multa e juros = valor × % juros ao mês × dias de atraso ÷ 30.
// A tela mostra o valor com esta classe e o repositório grava com ela: o que se vê é o que se paga.
public static class EncargosPagamento
{
    public readonly record struct Resultado(decimal Desconto, decimal Juros, decimal Multa, decimal Total, int DiasAtraso);

    public static Resultado Calcular(
        decimal valorOriginal,
        DateTime vencimento,
        DateTime pagamento,
        decimal percentualJuros,
        decimal percentualMulta,
        decimal percentualDesconto)
    {
        var diasAtraso = Math.Max((pagamento.Date - vencimento.Date).Days, 0);

        decimal desconto = 0, juros = 0, multa = 0;

        if (diasAtraso > 0)
        {
            multa = Dinheiro.Arredondar(valorOriginal * percentualMulta / 100m);
            juros = Dinheiro.Arredondar(valorOriginal * percentualJuros / 100m * diasAtraso / 30m);
        }
        else
        {
            desconto = Dinheiro.Arredondar(valorOriginal * percentualDesconto / 100m);
        }

        return new Resultado(
            desconto,
            juros,
            multa,
            Dinheiro.Arredondar(valorOriginal - desconto + juros + multa),
            diasAtraso);
    }
}
