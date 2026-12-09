using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Telas;

// Regras da tela de contas a pagar avulsas (ContasPagarAvulsaPagina e componentes) que não dependem de tela.
public static class ContaAvulsa
{
    // Situação exibida: a gravada, com PAGA/PARCIAL deduzidas do valor pago e VENCIDA para a pendente atrasada.
    public static string Situacao(ContasPagarAvulsa conta, DateTime hoje)
    {
        if (string.Equals(conta.Situacao, "CANCELADA", StringComparison.OrdinalIgnoreCase))
            return "CANCELADA";

        if (string.Equals(conta.Situacao, "PAGA", StringComparison.OrdinalIgnoreCase) ||
            (conta.ValorOriginal > 0 && conta.ValorPago >= conta.ValorOriginal))
            return "PAGA";

        if (string.Equals(conta.Situacao, "PARCIAL", StringComparison.OrdinalIgnoreCase) ||
            (conta.ValorPago > 0 && conta.ValorPago < conta.ValorOriginal))
            return "PARCIAL";

        if (conta.DataVencimento.Date < hoje.Date)
            return "VENCIDA";

        return "PENDENTE";
    }

    public static string Situacao(ContasPagarAvulsa conta) => Situacao(conta, DateTime.Today);

    public static string Rotulo(string situacao) => situacao switch
    {
        "PENDENTE" => "Pendente",
        "PARCIAL" => "Parcial",
        "PAGA" => "Paga",
        "VENCIDA" => "Vencida",
        "CANCELADA" => "Cancelada",
        _ => situacao
    };

    public static string Classe(string situacao) => situacao switch
    {
        "PAGA" => "status-active",
        "CANCELADA" => "status-inactive",
        "VENCIDA" => "status-danger",
        "PARCIAL" => "status-warning",
        _ => "status-pending"
    };

    public sealed record ParcelaCondicao(int NumeroParcela, decimal Percentual, int Dias, int? IdFormaPagamento);

    // Parcelas da conta pela condição de pagamento (mesma divisão das notas: Utils/Parcelamento).
    // Devolve a mensagem para o usuário quando a condição não serve.
    public static (List<ParcelaAvulsa> Parcelas, string? Erro) GerarParcelas(
        decimal valorOriginal, DateTime emissao, IReadOnlyList<ParcelaCondicao> condicao)
    {
        if (condicao.Count == 0)
            return ([], "A condição de pagamento não possui parcelas cadastradas.");

        var ordenadas = condicao.OrderBy(p => p.NumeroParcela).ToList();

        if (ordenadas.Any(p => p.Percentual <= 0))
            return ([], "Todos os percentuais das parcelas devem ser maiores que zero.");

        if (Dinheiro.Arredondar(ordenadas.Sum(p => p.Percentual)) != 100m)
            return ([], "A soma dos percentuais da condição de pagamento deve ser 100%.");

        if (ordenadas.Count > valorOriginal * 100m)
            return ([], "O valor original é insuficiente para gerar parcelas de pelo menos R$ 0,01.");

        var valores = Parcelamento.Dividir(valorOriginal, ordenadas.Select(p => p.Percentual).ToList());
        var parcelas = ordenadas.Select((p, i) => new ParcelaAvulsa
        {
            NumeroParcela = p.NumeroParcela,
            DataVencimento = emissao.Date.AddDays(p.Dias),
            Valor = valores[i],
            IdFormaPagamento = p.IdFormaPagamento
        }).ToList();

        if (parcelas.Any(p => p.Valor <= 0))
            return ([], "Não foi possível distribuir o valor entre as parcelas. Confira a condição de pagamento.");

        return (parcelas, null);
    }

    // Conferência das parcelas (possivelmente ajustadas pelo usuário) antes de gravar.
    public static string? ValidarParcelas(IReadOnlyList<ParcelaAvulsa> parcelas, decimal valorOriginal, DateTime emissao)
    {
        if (parcelas.Count == 0)
            return "Clique em Gerar parcelas antes de cadastrar.";

        if (parcelas.Any(p => p.Valor <= 0))
            return "O valor de cada parcela deve ser maior que zero.";

        if (parcelas.Any(p => p.Valor != Dinheiro.Arredondar(p.Valor)))
            return "Os valores das parcelas devem ter no máximo duas casas decimais.";

        if (parcelas.Any(p => p.IdFormaPagamento is null or <= 0))
            return "Selecione a forma de pagamento de todas as parcelas.";

        if (parcelas.Any(p => p.DataVencimento.Date < emissao.Date))
            return "Nenhum vencimento pode ser anterior à data de emissão.";

        if (Dinheiro.Arredondar(parcelas.Sum(p => p.Valor)) != valorOriginal)
            return "A soma das parcelas deve ser exatamente igual ao valor original.";

        return null;
    }
}

// Parcela da prévia da conta avulsa (o usuário pode ajustar vencimento, valor e forma antes de gravar).
public sealed class ParcelaAvulsa
{
    public int NumeroParcela { get; set; }
    public DateTime DataVencimento { get; set; }
    public decimal Valor { get; set; }
    public int? IdFormaPagamento { get; set; }
}

// Filtros da lista de contas avulsas (além do período, que é cortado no banco).
public sealed class FiltroContaAvulsa
{
    public string Texto { get; set; } = "";
    public string Fornecedor { get; set; } = "";
    public string Situacao { get; set; } = "";
    public DateTime? VencimentoInicial { get; set; }
    public DateTime? VencimentoFinal { get; set; }

    public bool Ativo =>
        !string.IsNullOrWhiteSpace(Texto) || !string.IsNullOrWhiteSpace(Fornecedor) ||
        !string.IsNullOrWhiteSpace(Situacao) || VencimentoInicial.HasValue || VencimentoFinal.HasValue;

    public void Limpar()
    {
        Texto = "";
        Fornecedor = "";
        Situacao = "";
        VencimentoInicial = null;
        VencimentoFinal = null;
    }

    public bool Aceita(ContasPagarAvulsa conta, string situacao)
    {
        var termo = Texto.Trim();
        var texto = $"{conta.NotaNumero} {conta.NotaModelo} {conta.NotaSerie} {conta.IdFornecedor} {conta.Fornecedor?.Fornecedor} {conta.NumeroParcela} {conta.TotalParcelas} {situacao}";

        if (termo.Length > 0 && !texto.Contains(termo, StringComparison.OrdinalIgnoreCase)) return false;
        if (Fornecedor.Length > 0 && conta.IdFornecedor.ToString() != Fornecedor) return false;
        if (Situacao.Length > 0 && situacao != Situacao) return false;
        if (VencimentoInicial.HasValue && conta.DataVencimento.Date < VencimentoInicial.Value.Date) return false;
        if (VencimentoFinal.HasValue && conta.DataVencimento.Date > VencimentoFinal.Value.Date) return false;

        return true;
    }
}
