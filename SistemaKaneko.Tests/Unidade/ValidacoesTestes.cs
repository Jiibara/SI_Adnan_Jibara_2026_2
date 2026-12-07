using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace SistemaKaneko.Tests.Unidade;

// Validações dos formulários ([Range]) executadas na cultura do sistema (pt-BR).
// Pega limites escritos como texto com ponto decimal ("999.99") sem ParseLimitsInInvariantCulture:
// em pt-BR eles não convertem e a validação derruba a tela (bug do cadastro rápido de serviço).
public class ValidacoesTestes
{
    public static IEnumerable<object[]> TodosOsRange()
    {
        var assembly = typeof(SistemaKaneko.Data.Banco).Assembly;

        foreach (var tipo in assembly.GetTypes())
        foreach (var propriedade in tipo.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        foreach (var range in propriedade.GetCustomAttributes<RangeAttribute>())
            yield return [$"{tipo.FullName}.{propriedade.Name}", range];
    }

    [Theory]
    [MemberData(nameof(TodosOsRange))]
    public void Range_funciona_na_cultura_pt_BR(string campo, RangeAttribute range)
    {
        var anterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
        try
        {
            // Valor no limite mínimo: tem que validar sem lançar exceção.
            var minimo = Convert.ChangeType(range.Minimum, range.OperandType, CultureInfo.InvariantCulture);
            var excecao = Record.Exception(() => range.IsValid(minimo));
            Assert.True(excecao is null, $"{campo}: {excecao?.Message}");
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }
}
