using SistemaKaneko.Data;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Tests.Unidade;

// Perfis prontos e o texto do histórico de permissões.
public class PermissoesTestes
{
    private static PerfilPermissao Perfil(string nome) => PerfisPermissao.Lista.Single(p => p.Nome == nome);

    [Fact]
    public void Tecnico_pode_editar_a_os_tecnica_mas_nao_abrir_os()
    {
        var tecnico = Perfil("Técnico");

        Assert.Equal([Acao.Pesquisar, Acao.Editar], tecnico.AcoesDe(ModulosSistema.Obter(ModulosSistema.OsTecnica)!));
        Assert.Equal([Acao.Pesquisar], tecnico.AcoesDe(ModulosSistema.Obter(ModulosSistema.OrdensServico)!));
        Assert.Empty(tecnico.AcoesDe(ModulosSistema.Obter(ModulosSistema.Usuarios)!));
    }

    [Fact]
    public void Cancelar_so_vale_nos_modulos_que_tem_cancelamento()
    {
        var admin = Perfil("Administrador");

        Assert.Contains(Acao.Cancelar, admin.AcoesDe(ModulosSistema.Obter(ModulosSistema.NotasEntrada)!));
        Assert.DoesNotContain(Acao.Cancelar, admin.AcoesDe(ModulosSistema.Obter(ModulosSistema.Clientes)!));
    }

    [Fact]
    public void Somente_consulta_nao_ve_usuarios_e_nao_altera_nada()
    {
        var consulta = Perfil("Somente consulta");

        Assert.Empty(consulta.AcoesDe(ModulosSistema.Obter(ModulosSistema.Usuarios)!));
        Assert.All(ModulosSistema.Todos.Where(m => m.Nome != ModulosSistema.Usuarios),
            m => Assert.Equal([Acao.Pesquisar], consulta.AcoesDe(m)));
    }

    [Fact]
    public void Todo_perfil_usa_so_modulos_do_catalogo()
    {
        var nomes = ModulosSistema.Todos.Select(m => m.Nome).ToHashSet();
        Assert.All(PerfisPermissao.Lista, p => Assert.All(p.Permissoes.Keys, k => Assert.Contains(k, nomes)));
    }

    [Fact]
    public void Historico_descreve_o_que_mudou_por_tela()
    {
        var antes = new Dictionary<string, List<string>>
        {
            [ModulosSistema.Clientes] = ["Pesquisar", "Excluir"],
            [ModulosSistema.Produtos] = ["Pesquisar"]
        };
        var depois = new Dictionary<string, List<string>>
        {
            [ModulosSistema.Clientes] = ["Pesquisar", "Incluir"],
            [ModulosSistema.Usuarios] = ["Pesquisar"]
        };

        var linhas = PermissoesRepository.DescreverDiferencas(antes, depois);

        Assert.Equal(
        [
            "Clientes: + Incluir, − Excluir",
            "Produtos: acesso removido",
            "Usuários: acesso concedido (Pesquisar)"
        ], linhas);
    }

    [Fact]
    public void Historico_sem_mudanca_fica_vazio()
    {
        var iguais = new Dictionary<string, List<string>> { [ModulosSistema.Clientes] = ["Pesquisar"] };
        Assert.Empty(PermissoesRepository.DescreverDiferencas(iguais, iguais));
    }
}
