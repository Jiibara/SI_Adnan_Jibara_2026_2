using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace SistemaKaneko.Tests.Unidade;

// O [Authorize] das telas vem dos _Imports.razor (Frontend/Components/ e Frontend/Modulos/), não de cada arquivo: uma tela
// movida para uma pasta sem _Imports ficaria aberta sem login. Estes testes leem os atributos compilados.
public class TelasAutorizacaoTestes
{
    private static readonly string[] Anonimas = ["Error", "EsqueceuSenha", "Login", "RedefinirSenha"];

    private static IEnumerable<Type> Telas() =>
        typeof(SistemaKaneko.Data.Banco).Assembly.GetTypes()
            .Where(t => t.GetCustomAttributes(typeof(RouteAttribute), false).Length > 0);

    [Fact]
    public void Toda_tela_exige_login_menos_as_de_acesso()
    {
        var abertas = Telas()
            .Where(t => !t.IsDefined(typeof(AuthorizeAttribute), true))
            .Select(t => t.Name)
            .OrderBy(n => n)
            .ToArray();

        Assert.Empty(abertas);
    }

    [Fact]
    public void So_as_telas_de_acesso_aceitam_anonimo()
    {
        var anonimas = Telas()
            .Where(t => t.IsDefined(typeof(AllowAnonymousAttribute), true))
            .Select(t => t.Name)
            .OrderBy(n => n)
            .ToArray();

        Assert.Equal(Anonimas, anonimas);
    }

    [Fact]
    public void Telas_dos_modulos_ficam_no_namespace_Telas()
    {
        var fora = Telas()
            .Where(t => t.Namespace != "SistemaKaneko.Telas" && t.Namespace != "SistemaKaneko.Components.Pages")
            .Select(t => t.FullName)
            .ToArray();

        Assert.Empty(fora);
    }
}
