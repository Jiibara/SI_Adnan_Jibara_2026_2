namespace SistemaKaneko.Utils;

// Divide um valor em parcelas pelos percentuais da condição de pagamento.
//
// Regra (definida com o usuário): cada parcela, menos a última, é arredondada PARA BAIXO no centavo;
// a última recebe o que faltar para fechar o total. Assim a soma é sempre exata e a sobra fica na última —
// ex.: R$ 50,00 em 33,33% / 33,33% / 33,34% = 16,66 + 16,66 + 16,68.
//
// Usado na gravação das contas (ContaPagarRepository, ContasReceberRepository) e nas prévias das telas
// ("Gerar parcelas" das notas e da conta avulsa): uma única regra para o que se vê e o que se grava.
public static class Parcelamento
{
    public static decimal[] Dividir(decimal total, IReadOnlyList<decimal> percentuais)
    {
        if (percentuais.Count == 0) return [];

        total = Math.Round(total, 2, MidpointRounding.AwayFromZero);

        var valores = new decimal[percentuais.Count];
        var distribuido = 0m;

        for (var i = 0; i < percentuais.Count - 1; i++)
        {
            valores[i] = Math.Round(total * percentuais[i] / 100m, 2, MidpointRounding.ToZero);
            distribuido += valores[i];
        }

        valores[^1] = total - distribuido;
        return valores;
    }
}
