namespace SistemaKaneko.Seguranca;

// Ações controladas por permissão (colunas pode_* de permissoes_usuarios).
public enum Acao
{
    Pesquisar,
    Incluir,
    Editar,
    Deletar,
    Cancelar
}

// Um módulo (tela) do sistema: nome gravado em modulos.modulo, rótulo e grupo da matriz.
public sealed record ModuloInfo(string Nome, string Rotulo, string Grupo, bool TemCancelar = false);

// Catálogo dos módulos com permissão. É a única fonte da lista: os que faltarem na tabela
// modulos são inseridos na inicialização (PermissoesRepository.SincronizarModulosAsync).
// Toda tela nova precisa de uma constante aqui, de uma entrada em Todos,
// do @attribute [Modulo(...)] na página e do item no NavMenu.
//
// Não importar com using static: as constantes têm o mesmo nome dos models (Clientes, Estados...).
public static class ModulosSistema
{
    // Nomes gravados em modulos.modulo (varchar(20)).
    public const string Paises = "PAISES";
    public const string Estados = "ESTADOS";
    public const string Cidades = "CIDADES";
    public const string Clientes = "CLIENTES";
    public const string Fornecedores = "FORNECEDORES";
    public const string Transportadores = "TRANSPORTADORES";
    public const string Veiculos = "VEICULOS";
    public const string Funcionarios = "FUNCIONARIOS";
    public const string FuncoesFuncionario = "FUNCOES_FUNCIONARIO";
    public const string Produtos = "PRODUTOS";
    public const string Marcas = "MARCAS";
    public const string Modelos = "MODELOS";
    public const string CategoriasProduto = "CATEGORIAS_PRODUTO";
    public const string Servicos = "SERVICOS";
    public const string Procedimentos = "PROCEDIMENTOS";
    public const string CategoriasServico = "CATEGORIAS_SERVICO";
    public const string Aparelhos = "APARELHOS";
    public const string TiposDefeito = "TIPOS_DEFEITO";
    public const string Defeitos = "DEFEITOS";
    public const string SituacoesOs = "SITUACOES_OS";
    public const string CondicoesPagamento = "CONDICOES_PAGAMENTO";
    public const string FormasPagamento = "FORMAS_PAGAMENTO";
    public const string ContasPagar = "CONTAS_PAGAR";
    public const string ContasPagarAvulsa = "CONTAS_PAGAR_AVULSA";
    public const string ContasReceber = "CONTAS_RECEBER";
    public const string Compras = "COMPRAS";
    public const string NotasEntrada = "NOTAS_ENTRADA";
    public const string NotasSaida = "NOTAS_SAIDA";
    public const string NotasServico = "NOTAS_SERVICO";
    public const string OrdensServico = "ORDENS_SERVICO";
    public const string OsTecnica = "OS_TECNICA";
    public const string Usuarios = "USUARIOS";

    public static readonly IReadOnlyList<ModuloInfo> Todos =
    [
        new(Paises, "Países", "Localização"),
        new(Estados, "Estados", "Localização"),
        new(Cidades, "Cidades", "Localização"),

        new(Clientes, "Clientes", "Parceiros"),
        new(Fornecedores, "Fornecedores", "Parceiros"),
        new(Transportadores, "Transportadores", "Parceiros"),
        new(Veiculos, "Veículos", "Parceiros"),

        new(Funcionarios, "Funcionários", "Funcionários"),
        new(FuncoesFuncionario, "Funções de Funcionário", "Funcionários"),

        new(Produtos, "Produtos", "Produtos"),
        new(Marcas, "Marcas", "Produtos"),
        new(Modelos, "Modelos", "Produtos"),
        new(CategoriasProduto, "Categorias de Produtos", "Produtos"),

        new(Servicos, "Serviços", "Serviços"),
        new(Procedimentos, "Procedimentos", "Serviços"),
        new(CategoriasServico, "Categorias de Serviços", "Serviços"),

        new(Aparelhos, "Aparelhos", "Cadastros de OS"),
        new(TiposDefeito, "Tipos de Defeito", "Cadastros de OS"),
        new(Defeitos, "Defeitos", "Cadastros de OS"),
        new(SituacoesOs, "Situações de OS", "Cadastros de OS"),

        new(CondicoesPagamento, "Condições de Pagamento", "Financeiro"),
        new(FormasPagamento, "Formas de Pagamento", "Financeiro"),
        new(ContasPagar, "Contas a Pagar", "Financeiro"),
        new(ContasPagarAvulsa, "Contas a Pagar Avulsa", "Financeiro", TemCancelar: true),
        new(ContasReceber, "Contas a Receber", "Financeiro"),

        new(Compras, "Compras", "Compras e Fiscal"),
        new(NotasEntrada, "Notas de Entrada", "Compras e Fiscal", TemCancelar: true),
        new(NotasSaida, "Notas de Saída", "Compras e Fiscal", TemCancelar: true),
        new(NotasServico, "Notas de Serviço", "Compras e Fiscal", TemCancelar: true),

        new(OrdensServico, "Ordens de Serviço", "Ordem de Serviço"),
        new(OsTecnica, "OS Técnica", "Ordem de Serviço"),

        new(Usuarios, "Usuários", "Sistema"),
    ];

    public static ModuloInfo? Obter(string nome) =>
        Todos.FirstOrDefault(m => m.Nome == nome);

    // Verbo usado na mensagem "Você não tem permissão para ...".
    public static string Verbo(Acao acao) => acao switch
    {
        Acao.Pesquisar => "consultar",
        Acao.Incluir => "incluir",
        Acao.Editar => "alterar",
        Acao.Deletar => "excluir",
        Acao.Cancelar => "cancelar",
        _ => "executar esta ação"
    };
}
