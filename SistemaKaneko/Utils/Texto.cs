using System.Globalization;

namespace SistemaKaneko.Utils;

// Utilitários de texto e formatação das telas.
// Importado em _Imports.razor com "using static": as telas usam Nulo(...) e Br direto.
public static class Texto
{
    // Cultura usada para moeda e datas nas telas (ToString("C2", Br), "dd/MM/yyyy").
    public static readonly CultureInfo Br = new("pt-BR");

    // Texto aparado, ou null quando vazio — para gravar NULL no banco em vez de "".
    public static string? Nulo(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
