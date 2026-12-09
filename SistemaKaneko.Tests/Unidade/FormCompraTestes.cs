using SistemaKaneko.Telas;

namespace SistemaKaneko.Tests.Unidade;

// Regras do formulário de pedido de compra que saíram da tela: datas, inclusão de itens e totais.
public class FormCompraTestes
{
    private static readonly DateTime Hoje = new(2026, 12, 9);

    [Fact]
    public void Data_da_compra_futura_e_recusada_e_a_previsao_acompanha()
    {
        var form = new FormCompra { DataCompra = Hoje.AddDays(-10), DataPrevisaoEntrega = Hoje.AddDays(-8) };

        Assert.Equal("A data da compra não pode ser futura.", form.AlterarDataCompra(Hoje.AddDays(1), Hoje));
        Assert.Equal(Hoje.AddDays(-10), form.DataCompra);

        Assert.Null(form.AlterarDataCompra(Hoje.AddDays(-5), Hoje));
        Assert.Equal(Hoje.AddDays(-5), form.DataCompra);
        Assert.Equal(Hoje.AddDays(-5), form.DataPrevisaoEntrega);

        Assert.Equal("A previsão não pode ser anterior à data da compra.", form.AlterarDataPrevisao(Hoje.AddDays(-6)));
        Assert.Null(form.AlterarDataPrevisao(null));
        Assert.Null(form.DataPrevisaoEntrega);
    }

    [Fact]
    public void Desconto_em_percentual_e_em_valor_se_acompanham()
    {
        var rascunho = new ItemCompraRascunho { ValorUnitario = 80m, DescontoPercentual = 10m };
        rascunho.RecalcularDescontoValor();
        Assert.Equal(8m, rascunho.DescontoValor);

        rascunho.DescontoValor = 20m;
        rascunho.RecalcularDescontoPercentual();
        Assert.Equal(25m, rascunho.DescontoPercentual);
    }

    [Fact]
    public void Adicionar_valida_o_item_recusa_repetido_e_recalcula()
    {
        var form = new FormCompra { ValorFrete = 10m };

        Assert.Equal("Selecione um produto.", form.Adicionar(new ItemCompraRascunho()));
        Assert.Equal("O desconto unitário não pode ser maior que o valor unitário.",
            form.Adicionar(new ItemCompraRascunho { IdProduto = 1, Quantidade = 1, ValorUnitario = 5m, DescontoValor = 6m }));

        Assert.Null(form.Adicionar(new ItemCompraRascunho { IdProduto = 1, Quantidade = 2, ValorUnitario = 50m, DescontoValor = 5m }));
        Assert.Equal("Este produto já foi adicionado à compra.",
            form.Adicionar(new ItemCompraRascunho { IdProduto = 1, Quantidade = 1, ValorUnitario = 1m }));

        Assert.Equal(100m, form.ValorProdutos);
        Assert.Equal(10m, form.ValorDesconto);
        Assert.Equal(100m, form.ValorTotal);
        Assert.Equal(10m, form.Itens[0].RateioFrete);

        form.Remover(form.Itens[0]);
        Assert.Equal(10m, form.ValorTotal);
    }
}
