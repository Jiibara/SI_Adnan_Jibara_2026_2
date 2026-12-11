using System.ComponentModel.DataAnnotations;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Telas;

// Formulário do pedido de compra (CompraPagina e componentes Compra*). Os totais, o rateio e o custo final
// vêm de Utils/CalculoNota, a mesma conta das notas.
public class FormCompra
{
    public static readonly (string Valor, string Rotulo)[] Situacoes =
    [
        ("ABERTA", "Aberta"),
        ("APROVADA", "Aprovada"),
        ("PARCIAL", "Parcial"),
        ("RECEBIDA", "Recebida"),
        ("CANCELADA", "Cancelada")
    ];

    public bool Novo { get; set; } = true;

    public int NumeroCompra { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um fornecedor.")]
    public int IdFornecedor { get; set; }

    [Required(ErrorMessage = "Informe a data da compra.")]
    public DateTime DataCompra { get; set; } = DateTime.Today;

    public DateTime? DataPrevisaoEntrega { get; set; }

    public int IdCondicaoPagamento { get; set; }

    public decimal ValorProdutos { get; set; }
    public decimal ValorDesconto { get; set; }
    public decimal ValorTotal { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Valor inválido.")]
    public decimal ValorFrete { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Valor inválido.")]
    public decimal ValorSeguro { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Valor inválido.")]
    public decimal OutrasDespesas { get; set; }

    [StringLength(500, ErrorMessage = "As observações aceitam até 500 caracteres.")]
    public string? Observacoes { get; set; }

    public string Situacao { get; set; } = "ABERTA";

    public List<FormItemCompra> Itens { get; set; } = [];

    public static string RotuloSituacao(string? situacao) =>
        Situacoes.FirstOrDefault(x => x.Valor == situacao).Rotulo ?? situacao ?? "";

    public static string ClasseSituacao(string? situacao) => situacao switch
    {
        "RECEBIDA" => "status-ativo",
        "CANCELADA" => "status-inativo",
        _ => "status-pendente"
    };

    // Data da compra: não pode ser futura; a previsão acompanha se ficar antes dela.
    public string? AlterarDataCompra(DateTime? data, DateTime hoje)
    {
        if (data is null) return "Informe a data da compra.";
        if (data.Value.Date > hoje.Date) return "A data da compra não pode ser futura.";

        DataCompra = data.Value.Date;
        if (DataPrevisaoEntrega is { } previsao && previsao.Date < DataCompra)
            DataPrevisaoEntrega = DataCompra;
        return null;
    }

    // Previsão de entrega: opcional, não antes da data da compra.
    public string? AlterarDataPrevisao(DateTime? data)
    {
        if (data is { } previsao && previsao.Date < DataCompra.Date)
            return "A previsão não pode ser anterior à data da compra.";

        DataPrevisaoEntrega = data?.Date;
        return null;
    }

    public void Recalcular()
    {
        var calculo = CalculoNota.Calcular(
            Itens.Select(i => new CalculoNota.Item(i.Quantidade, i.ValorUnitario, i.DescontoTotal)).ToList(),
            ValorFrete,
            ValorSeguro,
            OutrasDespesas);

        for (var indice = 0; indice < Itens.Count; indice++)
        {
            var item = Itens[indice];
            var calculado = calculo.Itens[indice];

            item.ValorTotal = calculado.ValorTotal;
            item.RateioFrete = calculado.RateioFrete;
            item.RateioSeguro = calculado.RateioSeguro;
            item.RateioOutras = calculado.RateioOutras;
            item.CustoFinal = calculado.CustoFinal;
        }

        ValorProdutos = calculo.ValorProdutos;
        ValorDesconto = calculo.ValorDesconto;
        ValorTotal = calculo.ValorTotal;
    }

    // Inclui o item do rascunho (ou devolve a mensagem para o usuário) e recalcula.
    public string? Adicionar(ItemCompraRascunho rascunho)
    {
        if (rascunho.Validar() is { } erro) return erro;

        if (Itens.Any(item => item.IdProduto == rascunho.IdProduto))
            return "Este produto já foi adicionado à compra.";

        Itens.Add(new FormItemCompra
        {
            IdProduto = rascunho.IdProduto,
            Nome = rascunho.Nome,
            Unidade = rascunho.Unidade,
            Quantidade = rascunho.Quantidade!.Value,
            ValorUnitario = rascunho.ValorUnitario!.Value,
            DescontoPercentual = rascunho.DescontoPercentual,
            DescontoValor = rascunho.DescontoValor
        });

        Recalcular();
        return null;
    }

    public void Remover(FormItemCompra item)
    {
        Itens.Remove(item);
        Recalcular();
    }

    // Comparação para "fechar sem salvar".
    public string Chave() =>
        string.Join("|",
            NumeroCompra, IdFornecedor, DataCompra, DataPrevisaoEntrega, IdCondicaoPagamento,
            ValorFrete, ValorSeguro, OutrasDespesas, Observacoes, Situacao,
            string.Join(";", Itens.Select(item =>
                $"{item.IdProduto},{item.Quantidade},{item.ValorUnitario},{item.DescontoPercentual},{item.DescontoValor}")));
}

public class FormItemCompra
{
    public int IdProduto { get; set; }
    public string Nome { get; set; } = "";
    public string Unidade { get; set; } = "";

    public decimal Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal DescontoPercentual { get; set; }
    public decimal DescontoValor { get; set; }

    public decimal ValorTotal { get; set; }
    public decimal RateioFrete { get; set; }
    public decimal RateioSeguro { get; set; }
    public decimal RateioOutras { get; set; }
    public decimal CustoFinal { get; set; }

    public decimal Bruto => Quantidade * ValorUnitario;
    public decimal DescontoTotal => Dinheiro.Arredondar(DescontoValor * Quantidade);
    public decimal RateioTotal => RateioFrete + RateioSeguro + RateioOutras;
    public bool DescontoExcede => DescontoValor > ValorUnitario;
}

// Item sendo digitado no quadro "Adicionar item": desconto em % ou em R$ por unidade, um calcula o outro.
public class ItemCompraRascunho
{
    public int IdProduto { get; set; }
    public string Nome { get; set; } = "";
    public string Unidade { get; set; } = "";

    public decimal? Quantidade { get; set; }
    public decimal? ValorUnitario { get; set; }
    public decimal DescontoPercentual { get; set; }
    public decimal DescontoValor { get; set; }

    public decimal Bruto => (Quantidade ?? 0) * (ValorUnitario ?? 0);
    public decimal DescontoTotal => Dinheiro.Arredondar(DescontoValor * (Quantidade ?? 0));
    public decimal Liquido => Dinheiro.Arredondar(Bruto - DescontoTotal);

    // Mudou valor unitário ou %: o R$ segue o %.
    public void RecalcularDescontoValor() =>
        DescontoValor = CalculoNota.DescontoUnitario(ValorUnitario ?? 0, DescontoPercentual);

    // Mudou o R$: o % segue o R$.
    public void RecalcularDescontoPercentual() =>
        DescontoPercentual = CalculoNota.PercentualDoDesconto(ValorUnitario ?? 0, DescontoValor);

    public string? Validar()
    {
        if (IdProduto == 0) return "Selecione um produto.";
        if (Quantidade is null or <= 0) return "Informe uma quantidade maior que zero.";
        if (ValorUnitario is null or < 0) return "Informe um valor unitário válido.";
        if (DescontoPercentual < 0 || DescontoValor < 0) return "O desconto não pode ser negativo.";
        if (DescontoValor > ValorUnitario.Value) return "O desconto unitário não pode ser maior que o valor unitário.";
        if (DescontoPercentual > 100) return "O desconto percentual não pode ultrapassar 100%.";
        return null;
    }
}
