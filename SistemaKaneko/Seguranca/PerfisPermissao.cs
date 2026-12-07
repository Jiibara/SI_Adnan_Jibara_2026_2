namespace SistemaKaneko.Seguranca;

// Perfil pronto de permissões: aplicado na tela de Usuários, preenche a matriz de uma vez
// (depois dá para ajustar tela por tela). Não é gravado no banco: o que fica gravado continua sendo
// a matriz do usuário em permissoes_usuarios.
//
// Permissoes: Módulo → ações, em letras: P pesquisar, I incluir, E editar, X excluir, C cancelar.
public sealed record PerfilPermissao(string Nome, string Descricao, IReadOnlyDictionary<string, string> Permissoes)
{
    // Ações do perfil no módulo (vazio = sem acesso). Cancelar só vale nos módulos que têm cancelamento.
    public IReadOnlyList<Acao> AcoesDe(ModuloInfo modulo)
    {
        if (!Permissoes.TryGetValue(modulo.Nome, out var letras)) return [];

        var acoes = new List<Acao>();
        foreach (var letra in letras.ToUpperInvariant())
        {
            Acao? acao = letra switch
            {
                'P' => Acao.Pesquisar,
                'I' => Acao.Incluir,
                'E' => Acao.Editar,
                'X' => Acao.Deletar,
                'C' when modulo.TemCancelar => Acao.Cancelar,
                _ => null
            };
            if (acao is { } a && !acoes.Contains(a)) acoes.Add(a);
        }

        // Qualquer ação implica pesquisar (abrir a tela).
        if (acoes.Count > 0 && !acoes.Contains(Acao.Pesquisar)) acoes.Insert(0, Acao.Pesquisar);
        return acoes;
    }
}

// Perfis prontos. Ajuste à vontade: são só modelos para preencher a matriz.
// Letras: P pesquisar, I incluir, E editar, X excluir, C cancelar.
public static class PerfisPermissao
{
    private static Dictionary<string, string> Todos(string letras, params string[] exceto) =>
        ModulosSistema.Todos
            .Where(m => !exceto.Contains(m.Nome))
            .ToDictionary(m => m.Nome, _ => letras);

    public static readonly IReadOnlyList<PerfilPermissao> Lista =
    [
        new("Administrador", "Acesso total, inclusive usuários e permissões",
            Todos("PIEXC")),

        new("Atendente", "Recepção: clientes, abertura de OS e consultas",
            new Dictionary<string, string>
            {
                [ModulosSistema.Clientes] = "PIE",
                [ModulosSistema.Cidades] = "P",
                [ModulosSistema.Aparelhos] = "P",
                [ModulosSistema.Modelos] = "PI",
                [ModulosSistema.Marcas] = "P",
                [ModulosSistema.Defeitos] = "P",
                [ModulosSistema.TiposDefeito] = "P",
                [ModulosSistema.SituacoesOs] = "P",
                [ModulosSistema.Produtos] = "P",
                [ModulosSistema.Servicos] = "P",
                [ModulosSistema.OrdensServico] = "PI",
                [ModulosSistema.OsTecnica] = "P",
                [ModulosSistema.ContasReceber] = "P",
            }),

        new("Técnico", "Bancada: parte técnica da OS e cadastros técnicos",
            new Dictionary<string, string>
            {
                [ModulosSistema.Clientes] = "P",
                [ModulosSistema.Aparelhos] = "P",
                [ModulosSistema.Modelos] = "PI",
                [ModulosSistema.Marcas] = "P",
                [ModulosSistema.Defeitos] = "PIE",
                [ModulosSistema.TiposDefeito] = "P",
                [ModulosSistema.SituacoesOs] = "P",
                [ModulosSistema.Produtos] = "P",
                [ModulosSistema.Servicos] = "P",
                [ModulosSistema.Procedimentos] = "PIE",
                [ModulosSistema.OrdensServico] = "P",
                [ModulosSistema.OsTecnica] = "PE",
            }),

        new("Financeiro", "Compras, notas fiscais e contas a pagar/receber",
            new Dictionary<string, string>
            {
                [ModulosSistema.Clientes] = "P",
                [ModulosSistema.Fornecedores] = "PIE",
                [ModulosSistema.Transportadores] = "PIE",
                [ModulosSistema.Produtos] = "P",
                [ModulosSistema.Servicos] = "P",
                [ModulosSistema.CondicoesPagamento] = "PIEX",
                [ModulosSistema.FormasPagamento] = "PIEX",
                [ModulosSistema.Compras] = "PIEX",
                [ModulosSistema.NotasEntrada] = "PIEC",
                [ModulosSistema.NotasSaida] = "PIEC",
                [ModulosSistema.NotasServico] = "PIEC",
                [ModulosSistema.ContasPagar] = "PE",
                [ModulosSistema.ContasPagarAvulsa] = "PIEC",
                [ModulosSistema.ContasReceber] = "PE",
                [ModulosSistema.OrdensServico] = "P",
            }),

        new("Somente consulta", "Vê todas as telas, sem alterar nada (exceto usuários)",
            Todos("P", ModulosSistema.Usuarios)),
    ];
}
