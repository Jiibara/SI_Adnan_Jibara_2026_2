using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components.Forms;

namespace SistemaKaneko.Components;

// InputNumber que aceita a caixa vazia: em campo não anulável (int, decimal...) vazio vale 0,
// em vez do aviso "The X field must be a number."; em campo anulável (int?) continua nulo.
// Use no lugar de InputNumber em todas as telas.
public class InputNumero<TValue> : InputNumber<TValue>
{
    private static readonly Type? TipoBase = Nullable.GetUnderlyingType(typeof(TValue));

    public InputNumero()
    {
        ParsingErrorMessage = "Informe um número válido.";
    }

    protected override bool TryParseValueFromString(
        string? value, [MaybeNullWhen(false)] out TValue result, [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (string.IsNullOrWhiteSpace(value) && TipoBase is null)
        {
            result = (TValue)Convert.ChangeType(0, typeof(TValue));
            validationErrorMessage = null;
            return true;
        }

        return base.TryParseValueFromString(value, out result, out validationErrorMessage);
    }
}
