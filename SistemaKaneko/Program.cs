using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Npgsql;
using SistemaKaneko.Components;
using SistemaKaneko.Data;
using SistemaKaneko.Seguranca;
using SistemaKaneko.Notificacoes;
using System.Globalization;

// "migrar": aplica as migracoes do banco e sai, sem subir o site (Data/Migracoes.cs).
if (args.Length > 0 && args[0] == Migracoes.Comando)
    return await Migracoes.ExecutarComandoAsync(args[1..], Console.Out);

var builder = WebApplication.CreateBuilder(args);

var cultura = new CultureInfo("pt-BR");

CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(cultura);
    options.SupportedCultures = new[] { cultura };
    options.SupportedUICultures = new[] { cultura };
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Banco de dados
builder.Services.AddSingleton(NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("Padrao")
        ?? throw new InvalidOperationException("Connection string 'Padrao' não encontrada.")));

// Login por cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.Cookie.Name = "kaneko.auth";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.AccessDeniedPath = "/acessonegado";
    });

builder.Services.AddAuthorization();

// Permissoes por modulo: [Modulo(...)] nas paginas + PermissoesService (um por circuito)
builder.Services.AddSingleton<IAuthorizationPolicyProvider, ModuloPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, ModuloHandler>();
builder.Services.AddScoped<PermissoesService>();
builder.Services.AddCascadingAuthenticationState();

// Repositórios e serviços
builder.Services.AddScoped<Banco>();
builder.Services.AddScoped<UsuariosRepository>();
builder.Services.AddScoped<PermissoesRepository>();
builder.Services.AddScoped<PaisesRepository>();
builder.Services.AddScoped<EstadosRepository>();
builder.Services.AddScoped<CidadesRepository>();
builder.Services.AddScoped<CondicoesPagamentoRepository>();
builder.Services.AddScoped<FornecedoresRepository>();
builder.Services.AddScoped<ContatosRepository>();
builder.Services.AddScoped<FormasPagamentoRepository>();
builder.Services.AddScoped<ClientesRepository>();
builder.Services.AddScoped<MarcasRepository>();
builder.Services.AddScoped<VeiculosRepository>();
builder.Services.AddScoped<CategoriasProdutoRepository>();
builder.Services.AddScoped<CategoriasServicoRepository>();
builder.Services.AddScoped<DefeitosRepository>();
builder.Services.AddScoped<TiposDefeitoRepository>();
builder.Services.AddScoped<AparelhosRepository>();
builder.Services.AddScoped<TransportadoresRepository>();
builder.Services.AddScoped<FuncoesFuncionarioRepository>();
builder.Services.AddScoped<FuncionariosRepository>();
builder.Services.AddScoped<ProdutosRepository>();
builder.Services.AddScoped<ServicosRepository>();
builder.Services.AddScoped<CompraRepository>();
builder.Services.AddScoped<NotaEntradaRepository>();
builder.Services.AddScoped<ContaPagarRepository>();
builder.Services.AddScoped<MovimentoEstoqueRepository>();
builder.Services.AddScoped<ContaPagarAvulsaRepository>();
builder.Services.AddScoped<ContasReceberRepository>();
builder.Services.AddScoped<NotaSaidaRepository>();
builder.Services.AddScoped<SituacoesOsRepository>();
builder.Services.AddScoped<OrdemServicoRepository>();
builder.Services.AddScoped<ModelosRepository>();
builder.Services.AddScoped<ProcedimentosRepository>();
builder.Services.AddScoped<PainelRepository>();
builder.Services.AddScoped<RecuperacaoSenhaRepository>();

// Recuperacao de senha por e-mail ("Esqueceu a senha?"): secoes Email e RecuperacaoSenha do appsettings.
// A senha do SMTP vem de user-secrets (Email:Senha) ou da variavel de ambiente Email__Senha.
builder.Services.Configure<OpcoesEmail>(builder.Configuration.GetSection(OpcoesEmail.Secao));
builder.Services.Configure<OpcoesRecuperacaoSenha>(builder.Configuration.GetSection(OpcoesRecuperacaoSenha.Secao));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LimiteTentativas>();
builder.Services.AddSingleton<IEnvioEmail, EnvioEmailSmtp>();
builder.Services.AddScoped<RecuperacaoSenhaService>();

var app = builder.Build();

// Garante que a tabela modulos tem todos os modulos do catalogo (Seguranca/ModulosSistema.cs).
try
{
    await PermissoesRepository.SincronizarModulosAsync(app.Services.GetRequiredService<NpgsqlDataSource>());
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Nao foi possivel sincronizar a tabela modulos.");
}

// So avisa no log: o sistema conecta como adminkerp, que nao pode alterar a estrutura do banco.
await Migracoes.VerificarPendentesAsync(app.Services.GetRequiredService<NpgsqlDataSource>(), app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync();
    return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
return 0;
