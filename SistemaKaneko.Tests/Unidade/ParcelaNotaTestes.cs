using SistemaKaneko.Telas;

namespace SistemaKaneko.Tests.Unidade;

// Prévia das parcelas das notas (ParcelaNota.Gerar): mesma divisão e vencimentos que o repositório grava.
public class ParcelaNotaTestes
{
    [Fact]
    public void Divide_pelos_percentuais_e_vence_emissao_mais_dias()
    {
        var emissao = new DateTime(2026, 1, 31, 15, 40, 0);
        ParcelaNota.Condicao[] condicao =
        [
            new(1, 0, 33.33m, "DINHEIRO"),
            new(2, 30, 33.33m, "BOLETO"),
            new(3, 60, 33.34m, "BOLETO")
        ];

        var parcelas = ParcelaNota.Gerar(50m, emissao, condicao);

        Assert.Equal([16.66m, 16.66m, 16.68m], parcelas.Select(p => p.Valor));
        Assert.Equal(
            [new DateTime(2026, 1, 31), new DateTime(2026, 3, 2), new DateTime(2026, 4, 1)],
            parcelas.Select(p => p.Vencimento));
        Assert.Equal([1, 2, 3], parcelas.Select(p => p.Numero));
        Assert.Equal("BOLETO", parcelas[2].Forma);
    }

    [Fact]
    public void Condicao_sem_parcelas_nao_gera_nada()
    {
        Assert.Empty(ParcelaNota.Gerar(100m, DateTime.Today, []));
    }
}
