using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace SistemaKaneko.Seguranca;

// Protege uma página pelo módulo: @attribute [Modulo(ModulosSistema.Clientes)].
// Exige a permissão "pesquisar" no módulo. Vale tanto no GET inicial (o endpoint do componente recebe
// o atributo) quanto na navegação interativa (AuthorizeRouteView).
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class ModuloAttribute : AuthorizeAttribute
{
    public const string Prefixo = "MODULO:";

    public ModuloAttribute(string modulo)
    {
        Modulo = modulo;
        Policy = Prefixo + modulo;
    }

    public string Modulo { get; }
}

public sealed class ModuloRequirement(string modulo) : IAuthorizationRequirement
{
    public string Modulo { get; } = modulo;
}

// Monta as políticas "MODULO:xxx" sob demanda; as demais vão para o provedor padrão.
public sealed class ModuloPolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider padrao = new(options);

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(ModuloAttribute.Prefixo, StringComparison.Ordinal))
        {
            var modulo = policyName[ModuloAttribute.Prefixo.Length..];
            var politica = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new ModuloRequirement(modulo))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(politica);
        }

        return padrao.GetPolicyAsync(policyName);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => padrao.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => padrao.GetFallbackPolicyAsync();
}

// Confere a permissão "pesquisar" do módulo. Usa o context.User (e não o AuthenticationStateProvider)
// porque também roda no pipeline HTTP, fora do circuito.
public sealed class ModuloHandler(PermissoesService permissoes) : AuthorizationHandler<ModuloRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ModuloRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;

        await permissoes.CarregarAsync(context.User);

        if (permissoes.Pode(requirement.Modulo, Acao.Pesquisar))
            context.Succeed(requirement);
    }
}
