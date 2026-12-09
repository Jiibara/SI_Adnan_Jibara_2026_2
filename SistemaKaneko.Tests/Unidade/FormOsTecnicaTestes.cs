using SistemaKaneko.Telas;

namespace SistemaKaneko.Tests.Unidade;

// Regras da parte técnica da OS que saíram da tela: distribuir equipamentos_os nos campos e voltar, e os totais.
public class FormOsTecnicaTestes
{
    [Theory]
    [InlineData("PROCESSADORES", FormOsTecnica.SlotProcessador)]
    [InlineData("Placa-Mãe", FormOsTecnica.SlotPlacaMae)]
    [InlineData("MEMÓRIA RAM", FormOsTecnica.SlotMemoria)]
    [InlineData("SSD / HD", FormOsTecnica.SlotArmazenamento)]
    [InlineData("CABOS", null)]
    [InlineData(null, null)]
    public void Categoria_define_o_campo_da_tela(string? categoria, string? slot) =>
        Assert.Equal(slot, FormOsTecnica.SlotDaCategoria(categoria));

    [Fact]
    public void Componentes_vao_para_os_campos_e_voltam_iguais_com_as_outras_linhas_preservadas()
    {
        var categorias = new Dictionary<int, string> { [1] = "PROCESSADOR", [2] = "PLACA MAE", [3] = "MEMORIA", [4] = "SSD", [5] = "CABOS" };
        var form = new FormOsTecnica
        {
            Equipamentos =
            [
                new() { IdProduto = 10, Quantidade = 1, IdCategoriaProduto = 1, Observacao = "OBS CPU" },
                new() { IdProduto = 20, Quantidade = 1, IdCategoriaProduto = 2, Observacao = "AM4" },
                new() { IdProduto = 30, Quantidade = 2, IdCategoriaProduto = 3, Observacao = "32GB" },
                new() { IdProduto = 40, Quantidade = 1, IdCategoriaProduto = 4, Observacao = "90%", Nome = "SSD 240" },
                new() { IdProduto = 50, Quantidade = 3, IdCategoriaProduto = 5, Observacao = "HDMI" }
            ]
        };

        form.PreencherComponentes(id => categorias.GetValueOrDefault(id));

        Assert.Equal((10, 20, 30), (form.IdProcessador, form.IdPlacaMae, form.IdMemoria));
        Assert.Equal(("AM4", "32GB"), (form.Socket, form.MemoriaMax));
        Assert.Equal("90%", Assert.Single(form.Armazenamentos).Usado);

        var gravar = form.MontarEquipamentos().OrderBy(e => e.IdProduto).ToList();

        Assert.Equal([10, 20, 30, 40, 50], gravar.Select(e => e.IdProduto));
        Assert.Equal(["OBS CPU", "AM4", "32GB", "90%", "HDMI"], gravar.Select(e => e.Observacao));
        Assert.Equal([1, 1, 2, 1, 3], gravar.Select(e => e.Quantidade));
    }

    [Fact]
    public void Trocar_a_placa_mae_grava_a_nova_com_o_socket_da_tela()
    {
        var form = new FormOsTecnica { IdPlacaMae = 99, Socket = "LGA1700" };

        var linha = Assert.Single(form.MontarEquipamentos());

        Assert.Equal((99, 1, "LGA1700"), (linha.IdProduto, linha.Quantidade, linha.Observacao));
    }

    [Fact]
    public void Totais_somam_servicos_e_pecas_com_desconto_e_garantia_zera_o_total_geral()
    {
        var servico = new FormOsServico { Quantidade = 2, ValorUnitario = 50m };
        servico.DefinirPercentual(10);                       // 5,00 por unidade
        var produto = new FormOsProduto { Quantidade = 1, ValorUnitario = 30m };
        produto.DefinirValor(3m);
        var form = new FormOsTecnica { Servicos = [servico], Produtos = [produto] };

        Assert.Equal(90m, form.TotalServicos);
        Assert.Equal(27m, form.TotalPecas);
        Assert.Equal(130m, form.Subtotal);
        Assert.Equal(13m, form.DescontoTotal);
        Assert.Equal(117m, form.TotalGeral);

        form.TemGarantia = true;
        Assert.Equal(0m, form.TotalGeral);
    }

    [Fact]
    public void Desconto_gravado_em_percentual_tem_preferencia_sobre_o_valor()
    {
        var item = new FormOsProduto { ValorUnitario = 200m };

        item.CarregarDesconto(5m, 10m);

        Assert.Equal(ModoDescontoOs.Percentual, item.Modo);
        Assert.Equal(10m, item.DescontoUnitario);
    }
}
