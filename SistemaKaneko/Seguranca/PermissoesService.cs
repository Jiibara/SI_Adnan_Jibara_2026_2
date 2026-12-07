using System.Security.Claims;
using Npgsql;

namespace SistemaKaneko.Seguranca;

// Permissões do usuário logado. Scoped: no Blazor Server existe um por circuito (aba).
//
// As permissões são relidas do banco a cada navegação (o ModuloHandler chama CarregarAsync
// ao abrir cada página) e, com a tela parada, a cada IntervaloAtualizacao
// (IniciarAtualizacaoPeriodica, ligado pelo NavMenu). Assim, permissão retirada ou usuário
// desativado vale na próxima navegação, sem precisar de F5; o menu se redesenha pelo evento Alteradas.
//
// Usuário inativo (ou sem linha em permissoes_usuarios) não tem permissão nenhuma.
public sealed class PermissoesService(NpgsqlDataSource db, ILogger<PermissoesService> logger) : IDisposable
{
    // Leituras feitas dentro deste intervalo são reaproveitadas (evita várias consultas na mesma navegação).
    private static readonly TimeSpan Validade = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan IntervaloAtualizacao = TimeSpan.FromSeconds(30);

    private readonly record struct Permissao(bool Pesquisar, bool Incluir, bool Editar, bool Deletar, bool Cancelar);

    private Dictionary<string, Permissao>? permissoes;
    private int? idUsuario;
    private Task? carga;
    private DateTime carregadoEm;
    private CancellationTokenSource? atualizacao;

    // Disparado quando uma releitura encontra permissões diferentes, para o menu se redesenhar.
    // Pode vir de fora do contexto de renderização: quem assina deve usar InvokeAsync.
    public event Action? Alteradas;

    // Id do usuário cujas permissões estão carregadas (null se ninguém).
    public int? IdUsuario => idUsuario;

    // A última leitura falhou (banco fora do ar). As permissões já carregadas continuam valendo;
    // sem nenhuma carregada, nada é liberado. O layout mostra um aviso enquanto for verdadeiro.
    public bool SemConexao { get; private set; }

    public static int? IdDoUsuario(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Carrega as permissões do usuário do user, relendo do banco se a última
    // leitura tiver mais de alguns segundos.
    public Task CarregarAsync(ClaimsPrincipal user)
    {
        var id = IdDoUsuario(user);

        if (id is null)
        {
            idUsuario = null;
            permissoes = [];
            carga = Task.CompletedTask;
            return carga;
        }

        // Mesmo usuário, leitura recente (ou em andamento) e sem erro: reaproveita.
        if (carga is not null && !carga.IsFaulted && idUsuario == id &&
            (!carga.IsCompleted || DateTime.UtcNow - carregadoEm < Validade))
            return carga;

        if (idUsuario != id) permissoes = null;
        idUsuario = id;
        carga = LerSeguroAsync(id.Value);
        return carga;
    }

    // Relê do banco agora (ex.: depois de o usuário alterar as próprias permissões).
    public async Task RecarregarAsync()
    {
        if (idUsuario is null) return;

        carga = LerSeguroAsync(idUsuario.Value);
        await carga;
    }

    // Liga a releitura periódica (uma vez por circuito). Chamado pelo NavMenu.
    public void IniciarAtualizacaoPeriodica()
    {
        if (atualizacao is not null) return;

        atualizacao = new CancellationTokenSource();
        _ = AtualizarPeriodicamenteAsync(atualizacao.Token);
    }

    // Verdadeiro se o usuário pode executar acao no modulo.
    // Antes de carregar, devolve sempre false.
    public bool Pode(string modulo, Acao acao)
    {
        if (permissoes is null || !permissoes.TryGetValue(modulo, out var p)) return false;

        return acao switch
        {
            Acao.Pesquisar => p.Pesquisar,
            Acao.Incluir => p.Incluir,
            Acao.Editar => p.Editar,
            Acao.Deletar => p.Deletar,
            Acao.Cancelar => p.Cancelar,
            _ => false
        };
    }

    private async Task AtualizarPeriodicamenteAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(IntervaloAtualizacao);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                if (idUsuario is not { } id) continue;

                // Falha do banco não escapa: LerSeguroAsync mantém o que já estava carregado
                // e tenta de novo no próximo ciclo.
                carga = LerSeguroAsync(id);
                await carga;
            }
        }
        catch (OperationCanceledException) { }
    }

    // Nunca lança: quem chama (menu, páginas, ModuloHandler) não quebra se o banco cair.
    private async Task LerSeguroAsync(int id)
    {
        try
        {
            await LerAsync(id);

            if (SemConexao)
            {
                SemConexao = false;
                Alteradas?.Invoke();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao ler as permissões do usuário {Id}", id);

            permissoes ??= [];
            carregadoEm = DateTime.UtcNow;

            if (!SemConexao)
            {
                SemConexao = true;
                Alteradas?.Invoke();
            }
        }
    }

    private async Task LerAsync(int id)
    {
        var lidas = new Dictionary<string, Permissao>(StringComparer.Ordinal);

        await using var cmd = db.CreateCommand("""
            SELECT m.modulo, p.pode_pesquisar, p.pode_incluir, p.pode_editar, p.pode_deletar, p.pode_cancelar
              FROM permissoes_usuarios p
              JOIN modulos m  ON m.id_modulo = p.id_modulo
              JOIN usuarios u ON u.id_usuario = p.id_usuario
             WHERE p.id_usuario = @id
               AND u.ativo IS TRUE
            """);
        cmd.Parameters.AddWithValue("@id", id);

        await using (var rd = await cmd.ExecuteReaderAsync())
        {
            while (await rd.ReadAsync())
            {
                lidas[rd.GetString(0)] = new Permissao(
                    rd.GetBoolean(1), rd.GetBoolean(2), rd.GetBoolean(3), rd.GetBoolean(4), rd.GetBoolean(5));
            }
        }

        var anteriores = permissoes;
        permissoes = lidas;
        carregadoEm = DateTime.UtcNow;

        if (anteriores is not null && !Iguais(anteriores, lidas))
            Alteradas?.Invoke();
    }

    private static bool Iguais(Dictionary<string, Permissao> a, Dictionary<string, Permissao> b) =>
        a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out var v) && v == kv.Value);

    public void Dispose()
    {
        atualizacao?.Cancel();
        atualizacao?.Dispose();
    }
}
