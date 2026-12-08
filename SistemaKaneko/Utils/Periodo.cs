namespace SistemaKaneko.Utils;

// Período das listas que crescem sempre (notas, contas, OS): a tela abre com os últimos 90 dias e o
// usuário amplia no FiltroPeriodo. O corte é feito no banco; o que ainda está em aberto (nota/conta
// PENDENTE, OS não fechada) aparece qualquer que seja a data.
public static class Periodo
{
    public const int Padrao = 90;

    // null = todo o período.
    public static readonly (int? Dias, string Rotulo)[] Opcoes =
    [
        (30, "Últimos 30 dias"),
        (90, "Últimos 90 dias"),
        (365, "Últimos 12 meses"),
        (null, "Todo o período")
    ];

    // Primeiro dia incluído, ou null para não cortar.
    public static DateTime? Desde(int? dias) =>
        dias is > 0 ? DateTime.Today.AddDays(-dias.Value) : null;
}
