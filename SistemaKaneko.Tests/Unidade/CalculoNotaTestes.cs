using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Totais, rateio e custo final das notas e do pedido de compra (Utils/CalculoNota), sem banco.
public class CalculoNotaTestes
{
    private static CalculoNota.Item Item(decimal quantidade, decimal unitario, decimal desconto = 0) =>
        new(quantidade, unitario, desconto);

    [Fact]
    public void Totais_somam_produtos_descontos_e_despesas()
    {
        var r = CalculoNota.Calcular([Item(2, 50m, 10m), Item(1, 30m)], frete: 12m, seguro: 3m, outras: 5m);

        Assert.Equal(130m, r.ValorProdutos);
        Assert.Equal(10m, r.ValorDesconto);
        Assert.Equal(140m, r.ValorTotal);   // 130 − 10 + 12 + 3 + 5
        Assert.Equal(90m, r.Itens[0].ValorTotal);
        Assert.Equal(30m, r.Itens[1].ValorTotal);
    }

    [Fact]
    public void Frete_e_rateado_pelo_valor_do_item_e_o_ultimo_fecha_o_total()
    {
        // 10,00 em três itens iguais: 3,33 + 3,33 + 3,34.
        var r = CalculoNota.Calcular([Item(1, 20m), Item(1, 20m), Item(1, 20m)], frete: 10m, seguro: 0, outras: 0);

        Assert.Equal([3.33m, 3.33m, 3.34m], r.Itens.Select(i => i.RateioFrete));
        Assert.Equal(10m, r.Itens.Sum(i => i.RateioFrete));
    }

    [Fact]
    public void Rateio_segue_a_proporcao_do_valor_liquido()
    {
        // Item de 75 e item de 25 (depois do desconto): 80% e 20% do seguro.
        var r = CalculoNota.Calcular([Item(1, 100m, 25m), Item(1, 25m)], frete: 0, seguro: 50m, outras: 0);

        Assert.Equal(37.50m, r.Itens[0].RateioSeguro);
        Assert.Equal(12.50m, r.Itens[1].RateioSeguro);
    }

    [Fact]
    public void Custo_final_inclui_os_rateios_por_unidade()
    {
        // 4 unidades a 10,00 (40,00) + frete 6,00 + seguro 2,00 + outras 2,00 = 50,00 → 12,50 por unidade.
        var r = CalculoNota.Calcular([Item(4, 10m)], frete: 6m, seguro: 2m, outras: 2m);

        Assert.Equal(12.50m, r.Itens[0].CustoFinal);
    }

    [Fact]
    public void Custo_final_usa_arredondamento_comercial()
    {
        // (10,00 + 0,01) ÷ 2 = 5,005 → 5,01 (o arredondamento padrão do .NET daria 5,00).
        var r = CalculoNota.Calcular([Item(2, 5m)], frete: 0.01m, seguro: 0, outras: 0);

        Assert.Equal(5.01m, r.Itens[0].CustoFinal);
    }

    [Fact]
    public void Desconto_maior_que_o_item_zera_o_valor_e_nao_recebe_rateio()
    {
        var r = CalculoNota.Calcular([Item(1, 10m, 15m), Item(1, 40m)], frete: 8m, seguro: 0, outras: 0);

        Assert.Equal(0m, r.Itens[0].ValorTotal);
        Assert.Equal(0m, r.Itens[0].RateioFrete);
        Assert.Equal(8m, r.Itens[1].RateioFrete);
    }

    [Fact]
    public void Sem_valor_nos_itens_nada_e_rateado()
    {
        var r = CalculoNota.Calcular([Item(1, 0m), Item(2, 0m)], frete: 9m, seguro: 1m, outras: 0);

        Assert.All(r.Itens, i => Assert.Equal(0m, i.RateioFrete + i.RateioSeguro + i.RateioOutras));
        Assert.Equal(10m, r.ValorTotal);   // a despesa continua no total da nota
    }

    [Fact]
    public void Nota_sem_itens_tem_so_as_despesas()
    {
        var r = CalculoNota.Calcular([], frete: 5m, seguro: 0, outras: 0);

        Assert.Empty(r.Itens);
        Assert.Equal(5m, r.ValorTotal);
    }

    [Fact]
    public void Quantidade_fracionada_e_aceita()
    {
        // Nota de serviço: 1,5 hora a 80,00.
        var r = CalculoNota.Calcular([Item(1.5m, 80m)], 0, 0, 0);

        Assert.Equal(120m, r.ValorTotal);
        Assert.Equal(80m, r.Itens[0].CustoFinal);
    }

    [Theory]
    [InlineData(19.90, 10, 1.99)]
    [InlineData(0.15, 50, 0.08)]     // 0,075 → 0,08 (comercial)
    [InlineData(100, 0, 0)]
    public void Desconto_unitario_pelo_percentual(decimal unitario, decimal percentual, decimal esperado) =>
        Assert.Equal(esperado, CalculoNota.DescontoUnitario(unitario, percentual));

    [Theory]
    [InlineData(19.90, 1.99, 10)]
    [InlineData(3, 1, 33.33)]
    [InlineData(0, 5, 0)]            // sem valor unitário não há percentual
    public void Percentual_pelo_desconto_unitario(decimal unitario, decimal desconto, decimal esperado) =>
        Assert.Equal(esperado, CalculoNota.PercentualDoDesconto(unitario, desconto));

    [Fact]
    public void Percentual_da_parcela_no_total()
    {
        Assert.Equal(33.32m, CalculoNota.Percentual(16.66m, 50m));   // parcela de R$ 50,00 em 3x
        Assert.Equal(0m, CalculoNota.Percentual(10m, 0m));
    }
}
