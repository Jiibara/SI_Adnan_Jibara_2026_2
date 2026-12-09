using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Pedido e resultado das listas paginadas no servidor (Utils/ConsultaPaginada).
public class ConsultaPaginadaTestes
{
    [Fact]
    public void Termo_da_pesquisa_escapa_curingas_do_ILIKE()
    {
        Assert.Null(new ConsultaPaginada { Texto = "   " }.Termo);
        Assert.Equal("%nota 12%", new ConsultaPaginada { Texto = " nota 12 " }.Termo);
        Assert.Equal(@"%50\%\_a\\b%", new ConsultaPaginada { Texto = @"50%_a\b" }.Termo);
    }

    [Fact]
    public void Abre_na_primeira_pagina_com_o_periodo_padrao()
    {
        var consulta = new ConsultaPaginada();

        Assert.Equal(1, consulta.Pagina);
        Assert.Equal(0, consulta.Deslocamento);
        Assert.Equal(Periodo.Desde(Periodo.Padrao), consulta.Desde);

        consulta.Pagina = 3;
        Assert.Equal(2 * ConsultaPaginada.TamanhoPadrao, consulta.Deslocamento);
    }

    [Theory]
    [InlineData(0, 1, 1, 0, 0)]
    [InlineData(50, 1, 1, 1, 50)]
    [InlineData(51, 2, 2, 51, 51)]
    [InlineData(336, 4, 7, 151, 200)]
    public void Faixa_e_total_de_paginas(int total, int pagina, int totalPaginas, int primeiro, int ultimo)
    {
        var resultado = new ResultadoPaginado<int>([], total, pagina, 50);

        Assert.Equal((totalPaginas, primeiro, ultimo), (resultado.TotalPaginas, resultado.Primeiro, resultado.Ultimo));
    }
}
