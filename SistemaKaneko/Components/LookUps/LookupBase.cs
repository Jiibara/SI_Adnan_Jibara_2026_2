using Microsoft.AspNetCore.Components;

namespace SistemaKaneko.Components.LookUps;

// Base das consultas (PaisLookup, EstadoLookup, ...): toast e permissões vêm de PaginaBase; Nulo() de Utils.Texto.
// O "+ Novo" de uma consulta abre a página de cadastro inteira com Embutido="true" dentro de <CadastroEmbutido>
// (ver FormularioBase); quando ela devolve o id, a consulta recarrega a lista e chama
// SelecionarCadastradoAsync.
public abstract class LookupBase : PaginaBase
{
    // Seleciona o registro recém-cadastrado ou, se não der (não veio na lista ou ficou inativo), avisa.
    protected async Task SelecionarCadastradoAsync<T>(T? registro, bool? ativo, EventCallback<T> onSelect)
        where T : class
    {
        if (registro is null)
        {
            MostrarToast("Cadastro concluído. Pesquise na lista para selecioná-lo.", true);
            return;
        }

        if (ativo != true)
        {
            MostrarToast("Cadastro concluído como inativo: ative-o para poder selecioná-lo.", true);
            return;
        }

        await onSelect.InvokeAsync(registro);
    }
}
