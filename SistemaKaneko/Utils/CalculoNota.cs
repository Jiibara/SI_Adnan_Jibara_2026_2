namespace SistemaKaneko.Utils;

// Cálculo dos itens e totais das notas de entrada, de saída e de serviço e do pedido de compra.
// As telas usam esta classe para mostrar e para montar o que vai ser gravado: o custo final do item
// (CustoFinal) entra no custo médio do estoque quando a nota de entrada é confirmada.
//
//   valor do item   = quantidade × valor unitário − desconto total do item (nunca negativo)
//   rateio          = frete, seguro e outras despesas divididos pelos itens na proporção do valor do item;
//                     cada um arredondado no centavo e o último recebe o que faltar (a soma fecha o total)
//   custo final     = (valor do item + rateios) ÷ quantidade
//   total da nota   = produtos − descontos + frete + seguro + outras despesas
//
// Todo arredondamento é comercial (Dinheiro.Arredondar).
public static class CalculoNota
{
    // DescontoTotal: desconto do item inteiro em R$ (não por unidade).
    public readonly record struct Item(decimal Quantidade, decimal ValorUnitario, decimal DescontoTotal);

    public readonly record struct ItemCalculado(
        decimal ValorTotal,
        decimal RateioFrete,
        decimal RateioSeguro,
        decimal RateioOutras,
        decimal CustoFinal);

    public sealed record Resultado(
        decimal ValorProdutos,
        decimal ValorDesconto,
        decimal ValorTotal,
        IReadOnlyList<ItemCalculado> Itens);

    public static Resultado Calcular(IReadOnlyList<Item> itens, decimal frete, decimal seguro, decimal outras)
    {
        var valores = itens
            .Select(i => Dinheiro.Arredondar(Math.Max(0, i.Quantidade * i.ValorUnitario - i.DescontoTotal)))
            .ToArray();

        var rateioFrete = Ratear(frete, valores);
        var rateioSeguro = Ratear(seguro, valores);
        var rateioOutras = Ratear(outras, valores);

        var calculados = new ItemCalculado[itens.Count];

        for (var i = 0; i < itens.Count; i++)
        {
            var rateios = rateioFrete[i] + rateioSeguro[i] + rateioOutras[i];

            // Item sem quantidade não chega a ser gravado (as telas exigem quantidade > 0).
            var custo = itens[i].Quantidade > 0
                ? Dinheiro.Arredondar((valores[i] + rateios) / itens[i].Quantidade)
                : itens[i].ValorUnitario;

            calculados[i] = new ItemCalculado(valores[i], rateioFrete[i], rateioSeguro[i], rateioOutras[i], custo);
        }

        var produtos = Dinheiro.Arredondar(itens.Sum(i => i.Quantidade * i.ValorUnitario));
        var descontos = Dinheiro.Arredondar(itens.Sum(i => i.DescontoTotal));

        return new Resultado(
            produtos,
            descontos,
            Dinheiro.Arredondar(produtos - descontos + frete + seguro + outras),
            calculados);
    }

    // Divide `total` na proporção dos `pesos`. Sem peso (todos zero), ninguém recebe nada.
    public static decimal[] Ratear(decimal total, IReadOnlyList<decimal> pesos)
    {
        var partes = new decimal[pesos.Count];
        var soma = pesos.Sum();

        if (soma <= 0 || pesos.Count == 0)
            return partes;

        var restante = total;

        for (var i = 0; i < pesos.Count; i++)
        {
            partes[i] = i == pesos.Count - 1
                ? restante
                : Dinheiro.Arredondar(total * pesos[i] / soma);

            restante -= partes[i];
        }

        return partes;
    }

    // Desconto por unidade em R$ a partir do percentual, e o percentual a partir do valor.
    public static decimal DescontoUnitario(decimal valorUnitario, decimal percentual) =>
        Dinheiro.Arredondar(valorUnitario * percentual / 100m);

    public static decimal PercentualDoDesconto(decimal valorUnitario, decimal descontoUnitario) =>
        valorUnitario > 0 ? Dinheiro.Arredondar(descontoUnitario / valorUnitario * 100m) : 0;

    // Quanto `parte` representa de `total`, em % (ex.: peso de cada parcela na nota).
    public static decimal Percentual(decimal parte, decimal total) =>
        total > 0 ? Dinheiro.Arredondar(parte / total * 100m) : 0;
}
