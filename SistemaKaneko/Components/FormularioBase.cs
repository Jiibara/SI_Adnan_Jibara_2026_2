using Microsoft.AspNetCore.Components;

namespace SistemaKaneko.Components;

// Base das telas com formulário em modal: além do toast (PaginaBase), controla o "fechar sem salvar".
//
// Uso:
//   - ao abrir o formulário: MarcarComoOriginal(ChaveForm());
//   - no botão/Esc de fechar:  FecharComConfirmacao(ChaveForm(), FecharModal);
//   - na marcação:             <ConfirmarDescarte Visivel="ConfirmandoDescarte"
//                                 OnContinuar="ContinuarEditando" OnDescartar="DescartarAlteracoes" />
// ChaveForm() é um texto com os valores do formulário; se mudou desde a abertura, pede confirmação.
public abstract class FormularioBase : PaginaBase
{
    private string? estadoOriginal;
    private Action? fecharAoDescartar;

    // ===== Tela de cadastro aberta dentro de uma consulta ("+ Novo" do XxxLookup) =====
    // A consulta renderiza a própria página de cadastro com Embutido="true" (dentro de <CadastroEmbutido>):
    // a página não mostra a listagem, abre o formulário completo de inclusão e, ao gravar, devolve o id novo
    // em OnCadastrado; ao fechar sem gravar, avisa OnFechado.

    // Verdadeiro quando a página está dentro de uma consulta: só o formulário de inclusão aparece.
    [Parameter] public bool Embutido { get; set; }

    // Recebe o id do registro incluído (só no modo Embutido).
    [Parameter] public EventCallback<int> OnCadastrado { get; set; }

    // Formulário fechado sem gravar (só no modo Embutido).
    [Parameter] public EventCallback OnFechado { get; set; }

    // Dentro de uma consulta, quem decide o acesso é a tela que abriu a consulta (não redireciona).
    protected override bool RedirecionaSemAcesso => !Embutido;

    // Chamar logo depois de incluir: no modo embutido avisa a consulta e devolve true (a página não
    // recarrega a lista nem mostra o toast, porque a consulta seleciona o registro e fecha).
    // Uso: if (cadastro && await CadastroConcluidoAsync(p.IdMarca)) return;
    protected async Task<bool> CadastroConcluidoAsync(int id)
    {
        if (!Embutido) return false;
        await OnCadastrado.InvokeAsync(id);
        return true;
    }

    // Verdadeiro enquanto o diálogo "Fechar sem salvar?" está aberto.
    protected bool ConfirmandoDescarte { get; private set; }

    protected void MarcarComoOriginal(string estado) => estadoOriginal = estado;

    protected bool Alterado(string estadoAtual) => estadoAtual != estadoOriginal;

    // Fecha direto se nada mudou; senão abre a confirmação e só fecha se o usuário descartar.
    protected void FecharComConfirmacao(string estadoAtual, Action fechar)
    {
        if (Embutido)
        {
            // Fechar o formulário de uma página embutida é fechar o cadastro inteiro (volta para a consulta).
            var fecharModal = fechar;
            fechar = () => { fecharModal(); _ = OnFechado.InvokeAsync(); };
        }

        if (Alterado(estadoAtual))
        {
            fecharAoDescartar = fechar;
            ConfirmandoDescarte = true;
            return;
        }

        fechar();
    }

    protected void ContinuarEditando()
    {
        ConfirmandoDescarte = false;
        fecharAoDescartar = null;
    }

    protected void DescartarAlteracoes()
    {
        var fechar = fecharAoDescartar;
        ContinuarEditando();
        fechar?.Invoke();
    }
}
