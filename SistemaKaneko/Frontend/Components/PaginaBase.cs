using Microsoft.AspNetCore.Components;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Components;

// Base das páginas e consultas: controla a mensagem (toast) exibida por ToastMessage,
// que some sozinha depois de alguns segundos, e expõe as permissões do usuário logado
// (Pode para mostrar/esconder botões, SemPermissao como guarda nos métodos).
public abstract class PaginaBase : ComponentBase, IDisposable
{
    private CancellationTokenSource? _toastCts;

    private PermissoesService permissoes = default!;

    // Permissões do usuário logado. Ao injetar, a página passa a ser avisada quando elas mudam.
    [Inject]
    protected PermissoesService Permissoes
    {
        get => permissoes;
        set
        {
            if (permissoes is not null) permissoes.Alteradas -= AoAlterarPermissoes;
            permissoes = value;
            permissoes.Alteradas += AoAlterarPermissoes;
        }
    }

    [Inject] private NavigationManager NavegacaoPermissoes { get; set; } = default!;

    // As permissões foram relidas e mudaram: se a página perdeu o acesso, vai para "Acesso negado";
    // senão, redesenha (botões que dependem de Pode(...) aparecem/somem sem F5).
    private void AoAlterarPermissoes()
    {
        _ = InvokeAsync(async () =>
        {
            var modulo = (ModuloAttribute?)Attribute.GetCustomAttribute(GetType(), typeof(ModuloAttribute));
            if (RedirecionaSemAcesso && modulo is not null && !permissoes.Pode(modulo.Modulo, Acao.Pesquisar))
            {
                NavegacaoPermissoes.NavigateTo("/acessonegado", replace: true);
                return;
            }

            try
            {
                await AoAlterarPermissoesAsync();
            }
            catch (ObjectDisposedException) { return; }

            StateHasChanged();
        });
    }

    // Se a página vai para "Acesso negado" ao perder o "pesquisar" do próprio [Modulo].
    // Falso numa página de cadastro aberta dentro de uma consulta (FormularioBase.Embutido).
    protected virtual bool RedirecionaSemAcesso => true;

    // Chamado quando as permissões do usuário mudam, antes de redesenhar a página.
    // Sobrescreva para recarregar dados que dependem delas (ex.: blocos do painel inicial).
    protected virtual Task AoAlterarPermissoesAsync() => Task.CompletedTask;

    // Verdadeiro se o usuário logado pode executar a ação no módulo.
    protected bool Pode(string modulo, Acao acao) => Permissoes.Pode(modulo, acao);

    // Guarda para o início de Salvar/Excluir/Cancelar...: se o usuário não pode, mostra o aviso e devolve true.
    // Uso: if (SemPermissao(ModulosSistema.Clientes, Acao.Deletar)) return;
    protected bool SemPermissao(string modulo, Acao acao)
    {
        if (Permissoes.Pode(modulo, acao)) return false;

        MostrarToast($"Você não tem permissão para {ModulosSistema.Verbo(acao)} em {ModulosSistema.Obter(modulo)?.Rotulo ?? modulo}.", false);
        return true;
    }

    protected string MensagemToast { get; private set; } = "";
    protected bool ToastSucesso { get; private set; }

    protected void MostrarToast(string mensagem, bool sucesso)
    {
        _toastCts?.Cancel();
        _toastCts?.Dispose();
        _toastCts = new CancellationTokenSource();

        MensagemToast = mensagem;
        ToastSucesso = sucesso;

        _ = OcultarToastAsync(_toastCts.Token);
    }

    protected void FecharToast()
    {
        _toastCts?.Cancel();
        MensagemToast = "";
    }

    private async Task OcultarToastAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(3500, token);

            await InvokeAsync(() =>
            {
                if (token.IsCancellationRequested) return;

                MensagemToast = "";
                StateHasChanged();
            });
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    public virtual void Dispose()
    {
        if (permissoes is not null) permissoes.Alteradas -= AoAlterarPermissoes;
        _toastCts?.Cancel();
        _toastCts?.Dispose();
        GC.SuppressFinalize(this);
    }
}
