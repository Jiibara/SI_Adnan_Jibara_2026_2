using SistemaKaneko.Utils;

namespace SistemaKaneko.Telas;

// Parcela da prévia das notas (entrada, saída e serviço): mostrada em <ParcelasNota>, não é gravada.
// As contas são geradas na confirmação da nota pelo repositório, com a mesma divisão (Utils/Parcelamento).
public class ParcelaNota
{
    public int Numero { get; set; }
    public DateTime Vencimento { get; set; }
    public decimal Valor { get; set; }
    public string Forma { get; set; } = "";

    // Parcela configurada na condição de pagamento.
    public record Condicao(int Numero, int Dias, decimal Percentual, string Forma);

    // Divide o total pelos percentuais (para baixo; a última fecha o total) e vence emissão + dias.
    public static List<ParcelaNota> Gerar(decimal total, DateTime emissao, IReadOnlyList<Condicao> condicoes)
    {
        var valores = Parcelamento.Dividir(total, condicoes.Select(c => c.Percentual).ToList());

        return condicoes.Select((c, i) => new ParcelaNota
        {
            Numero = c.Numero,
            Vencimento = emissao.Date.AddDays(c.Dias),
            Valor = valores[i],
            Forma = c.Forma
        }).ToList();
    }
}
