using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Divisão do valor da nota em parcelas: cada parcela é arredondada para baixo e a última fecha o total.
// É a mesma regra das contas gravadas e da prévia "Gerar parcelas" das telas.
public class ParcelamentoTestes
{
    [Fact]
    public void Ultima_parcela_fica_com_a_sobra()
    {
        // 16,665 + 16,665 + 16,67: as duas primeiras caem para 16,66 e a de 34% fecha com 16,68.
        Assert.Equal([16.66m, 16.66m, 16.68m], Parcelamento.Dividir(50m, [33.33m, 33.33m, 33.34m]));
    }

    [Theory]
    [InlineData(100, new[] { 33.33, 33.33, 33.34 })]
    [InlineData(1000, new[] { 33.33, 33.33, 33.34 })]
    [InlineData(99.99, new[] { 50.0, 50.0 })]
    [InlineData(10, new[] { 30.0, 30.0, 40.0 })]
    [InlineData(0.05, new[] { 33.33, 33.33, 33.34 })]
    [InlineData(2900, new[] { 33.33, 33.33, 33.34 })]
    public void Soma_sempre_igual_ao_total(double total, double[] percentuais)
    {
        var valores = Parcelamento.Dividir((decimal)total, percentuais.Select(p => (decimal)p).ToList());

        Assert.Equal((decimal)total, valores.Sum());
        Assert.All(valores, v => Assert.Equal(v, Math.Round(v, 2)));  // centavos exatos
    }

    [Fact]
    public void Parcelas_iguais_quando_a_divisao_e_exata()
    {
        Assert.Equal([25m, 25m], Parcelamento.Dividir(50m, [50m, 50m]));
        Assert.Equal([100m], Parcelamento.Dividir(100m, [100m]));
    }

    [Fact]
    public void A_ultima_nunca_e_menor_que_as_anteriores_de_mesmo_percentual()
    {
        // 100,00 em 3 x 33,33/33,33/33,34: 33,33 + 33,33 + 33,34.
        Assert.Equal([33.33m, 33.33m, 33.34m], Parcelamento.Dividir(100m, [33.33m, 33.33m, 33.34m]));
        // 10,00 em 3 x 33,33/33,33/33,34: 3,33 + 3,33 + 3,34.
        Assert.Equal([3.33m, 3.33m, 3.34m], Parcelamento.Dividir(10m, [33.33m, 33.33m, 33.34m]));
    }

    [Fact]
    public void Sem_parcelas_devolve_vazio() => Assert.Empty(Parcelamento.Dividir(50m, []));
}
