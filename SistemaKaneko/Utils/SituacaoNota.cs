namespace SistemaKaneko.Utils;

// Rótulo e classe CSS da situação das notas fiscais (entrada, saída e serviço: PENDENTE, CONFERIDA, CANCELADA).
// Compras, contas e OS têm situações próprias e continuam com o mapeamento nas suas telas.
public static class SituacaoNota
{
    public static string Rotulo(string? situacao) =>
        situacao?.ToUpperInvariant() switch
        {
            "PENDENTE" => "Pendente",
            "CONFERIDA" => "Conferida",
            "CANCELADA" => "Cancelada",
            _ => situacao ?? ""
        };

    public static string Classe(string? situacao) =>
        situacao?.ToUpperInvariant() switch
        {
            "CONFERIDA" => "status-ativo",
            "CANCELADA" => "status-inativo",
            _ => "status-pendente"
        };
}
