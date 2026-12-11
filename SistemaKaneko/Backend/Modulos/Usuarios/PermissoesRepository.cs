using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Data;

public class PermissoesRepository(NpgsqlDataSource db)
{
    public async Task<List<Modulos>> ListarModulosAsync()
    {
        var lista = new List<Modulos>();

        await using var cmd = db.CreateCommand("""
            SELECT id_modulo, modulo, data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao
              FROM modulos
             ORDER BY id_modulo
            """);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            lista.Add(new Modulos
            {
                IdModulo = rd.GetInt32(0),
                Modulo = rd.GetString(1),
                DataCriacao = rd.GetDateTime(2),
                DataUltimaAlteracao = rd.GetDateTime(3),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(4) ? null : rd.GetInt32(4)
            });
        }

        return lista;
    }

    public async Task<List<PermissoesUsuario>> ListarDoUsuarioAsync(int idUsuario)
    {
        var lista = new List<PermissoesUsuario>();

        await using var cmd = db.CreateCommand("""
            SELECT p.id_usuario, p.id_modulo, m.modulo,
                   p.pode_pesquisar, p.pode_incluir, p.pode_editar, p.pode_deletar, p.pode_cancelar
              FROM permissoes_usuarios p
              JOIN modulos m ON m.id_modulo = p.id_modulo
             WHERE p.id_usuario = @id
            """);
        cmd.Parameters.AddWithValue("@id", idUsuario);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            lista.Add(new PermissoesUsuario
            {
                IdUsuario = rd.GetInt32(0),
                IdModulo = rd.GetInt32(1),
                Modulo = new Modulos { IdModulo = rd.GetInt32(1), Modulo = rd.GetString(2) },
                PodePesquisar = rd.GetBoolean(3),
                PodeIncluir = rd.GetBoolean(4),
                PodeEditar = rd.GetBoolean(5),
                PodeDeletar = rd.GetBoolean(6),
                PodeCancelar = rd.GetBoolean(7)
            });
        }

        return lista;
    }

    // Troca todas as permissões do usuário pelas da lista (só grava as linhas com alguma ação marcada).
    // Roda dentro da transação de quem chama (UsuariosRepository), para gravar usuário e permissões juntos.
    public static async Task SalvarAsync(NpgsqlConnection con, NpgsqlTransaction tx, int idUsuario,
        IEnumerable<PermissoesUsuario> permissoes)
    {
        await using (var del = new NpgsqlCommand(
            "DELETE FROM permissoes_usuarios WHERE id_usuario = @id", con, tx))
        {
            del.Parameters.AddWithValue("@id", idUsuario);
            await del.ExecuteNonQueryAsync();
        }

        foreach (var p in permissoes)
        {
            // Qualquer ação implica poder pesquisar (abrir a tela).
            var pesquisar = p.PodePesquisar || p.PodeIncluir || p.PodeEditar || p.PodeDeletar || p.PodeCancelar;
            if (!pesquisar) continue;

            await using var ins = new NpgsqlCommand("""
                INSERT INTO permissoes_usuarios
                       (id_usuario, id_modulo, pode_pesquisar, pode_incluir, pode_editar, pode_deletar, pode_cancelar)
                VALUES (@idUsuario, @idModulo, TRUE, @incluir, @editar, @deletar, @cancelar)
                """, con, tx);

            ins.Parameters.AddWithValue("@idUsuario", idUsuario);
            ins.Parameters.AddWithValue("@idModulo", p.IdModulo);
            ins.Parameters.AddWithValue("@incluir", p.PodeIncluir);
            ins.Parameters.AddWithValue("@editar", p.PodeEditar);
            ins.Parameters.AddWithValue("@deletar", p.PodeDeletar);
            ins.Parameters.AddWithValue("@cancelar", p.PodeCancelar);
            await ins.ExecuteNonQueryAsync();
        }
    }

    // ===================== Histórico (scripts/historico-permissoes.sql) =====================

    // Ações gravadas no histórico, por módulo: { "CLIENTES": ["Pesquisar", "Incluir"] }.
    public static async Task<Dictionary<string, List<string>>> PermissoesAtuaisAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, int idUsuario)
    {
        var mapa = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        await using var cmd = new NpgsqlCommand("""
            SELECT m.modulo, p.pode_pesquisar, p.pode_incluir, p.pode_editar, p.pode_deletar, p.pode_cancelar
              FROM permissoes_usuarios p
              JOIN modulos m ON m.id_modulo = p.id_modulo
             WHERE p.id_usuario = @id
            """, con, tx);
        cmd.Parameters.AddWithValue("@id", idUsuario);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var acoes = Acoes(rd.GetBoolean(1), rd.GetBoolean(2), rd.GetBoolean(3), rd.GetBoolean(4), rd.GetBoolean(5));
            if (acoes.Count > 0) mapa[rd.GetString(0)] = acoes;
        }

        return mapa;
    }

    // Converte a lista da tela (por IdModulo) no mesmo formato de PermissoesAtuaisAsync,
    // com a mesma regra de SalvarAsync (qualquer ação implica pesquisar).
    public static async Task<Dictionary<string, List<string>>> PermissoesDaListaAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, IEnumerable<PermissoesUsuario> lista)
    {
        var nomes = new Dictionary<int, string>();
        await using (var cmd = new NpgsqlCommand("SELECT id_modulo, modulo FROM modulos", con, tx))
        await using (var rd = await cmd.ExecuteReaderAsync())
        {
            while (await rd.ReadAsync()) nomes[rd.GetInt32(0)] = rd.GetString(1);
        }

        var mapa = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var p in lista)
        {
            var pesquisar = p.PodePesquisar || p.PodeIncluir || p.PodeEditar || p.PodeDeletar || p.PodeCancelar;
            var acoes = Acoes(pesquisar, p.PodeIncluir, p.PodeEditar, p.PodeDeletar, p.PodeCancelar);
            if (acoes.Count > 0 && nomes.TryGetValue(p.IdModulo, out var nome)) mapa[nome] = acoes;
        }

        return mapa;
    }

    // Texto "Clientes: + Incluir, − Excluir" com o que mudou entre as duas versões (uma linha por tela).
    public static List<string> DescreverDiferencas(
        IReadOnlyDictionary<string, List<string>> antes, IReadOnlyDictionary<string, List<string>> depois)
    {
        var linhas = new List<string>();

        // Na ordem do catálogo; módulos fora do catálogo vão no fim.
        var ordem = ModulosSistema.Todos.Select(m => m.Nome)
            .Concat(antes.Keys).Concat(depois.Keys).Distinct();

        foreach (var modulo in ordem)
        {
            antes.TryGetValue(modulo, out var a);
            depois.TryGetValue(modulo, out var d);
            a ??= [];
            d ??= [];

            var rotulo = ModulosSistema.Obter(modulo)?.Rotulo ?? modulo;

            if (a.Count == 0 && d.Count > 0)
                linhas.Add($"{rotulo}: acesso concedido ({string.Join(", ", d)})");
            else if (a.Count > 0 && d.Count == 0)
                linhas.Add($"{rotulo}: acesso removido");
            else
            {
                var mudancas = d.Except(a).Select(x => "+ " + x)
                    .Concat(a.Except(d).Select(x => "− " + x))
                    .ToList();
                if (mudancas.Count > 0)
                    linhas.Add($"{rotulo}: {string.Join(", ", mudancas)}");
            }
        }

        return linhas;
    }

    // Grava uma linha no histórico dentro da transação de quem chama. Quem fez e quando vêm do trigger de
    // auditoria. Se a tabela ainda não foi criada (script não rodado), não faz nada.
    public static async Task RegistrarHistoricoAsync(NpgsqlConnection con, NpgsqlTransaction tx,
        int idUsuario, string acao, string alteracoes,
        IReadOnlyDictionary<string, List<string>>? antes, IReadOnlyDictionary<string, List<string>>? depois)
    {
        if (!await HistoricoInstaladoAsync(con, tx)) return;

        await using var cmd = new NpgsqlCommand("""
            INSERT INTO historico_permissoes (id_usuario, acao, alteracoes, permissoes_antes, permissoes_depois)
            VALUES (@idUsuario, @acao, @alteracoes, @antes, @depois)
            """, con, tx);
        cmd.Parameters.AddWithValue("@idUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@acao", acao);
        cmd.Parameters.AddWithValue("@alteracoes", alteracoes);
        cmd.Parameters.Add(new NpgsqlParameter("@antes", NpgsqlTypes.NpgsqlDbType.Jsonb)
        {
            Value = antes is null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(antes)
        });
        cmd.Parameters.Add(new NpgsqlParameter("@depois", NpgsqlTypes.NpgsqlDbType.Jsonb)
        {
            Value = depois is null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(depois)
        });
        await cmd.ExecuteNonQueryAsync();
    }

    // Histórico do usuário, do mais recente ao mais antigo. Null se a tabela ainda não existe.
    public async Task<List<HistoricoPermissoes>?> ListarHistoricoAsync(int idUsuario)
    {
        await using (var existe = db.CreateCommand("SELECT to_regclass('public.historico_permissoes') IS NOT NULL"))
        {
            if (await existe.ExecuteScalarAsync() is not true) return null;
        }

        var lista = new List<HistoricoPermissoes>();

        await using var cmd = db.CreateCommand("""
            SELECT h.id_historico, h.id_usuario, h.acao, h.alteracoes,
                   h.permissoes_antes::text, h.permissoes_depois::text,
                   h.data_criacao, h.data_ultima_alteracao, h.id_usuario_ultima_alteracao,
                   a.usuario AS autor
              FROM historico_permissoes h
              LEFT JOIN usuarios a ON a.id_usuario = h.id_usuario_ultima_alteracao
             WHERE h.id_usuario = @id
             ORDER BY h.id_historico DESC
            """);
        cmd.Parameters.AddWithValue("@id", idUsuario);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            lista.Add(new HistoricoPermissoes
            {
                IdHistorico = rd.GetInt32(0),
                IdUsuario = rd.GetInt32(1),
                Acao = rd.GetString(2),
                Alteracoes = rd.GetString(3),
                PermissoesAntes = rd.IsDBNull(4) ? null : rd.GetString(4),
                PermissoesDepois = rd.IsDBNull(5) ? null : rd.GetString(5),
                DataCriacao = rd.GetDateTime(6),
                DataUltimaAlteracao = rd.GetDateTime(7),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(8) ? null : rd.GetInt32(8),
                Autor = rd.IsDBNull(9) ? null : rd.GetString(9)
            });
        }

        return lista;
    }

    private static async Task<bool> HistoricoInstaladoAsync(NpgsqlConnection con, NpgsqlTransaction tx)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT to_regclass('public.historico_permissoes') IS NOT NULL", con, tx);
        return await cmd.ExecuteScalarAsync() is true;
    }

    private static List<string> Acoes(bool pesquisar, bool incluir, bool editar, bool deletar, bool cancelar)
    {
        var acoes = new List<string>();
        if (pesquisar) acoes.Add("Pesquisar");
        if (incluir) acoes.Add("Incluir");
        if (editar) acoes.Add("Editar");
        if (deletar) acoes.Add("Excluir");
        if (cancelar) acoes.Add("Cancelar");
        return acoes;
    }

    // Insere em modulos os módulos do catálogo que ainda não existem. Chamado na inicialização.
    // Não passa por Banco.TransacaoAsync (não há usuário logado); o trigger aceita a ausência de app.current_user_id.
    public static async Task SincronizarModulosAsync(NpgsqlDataSource ds)
    {
        await using var con = await ds.OpenConnectionAsync();

        foreach (var m in ModulosSistema.Todos)
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO modulos (modulo) VALUES (@modulo) ON CONFLICT (modulo) DO NOTHING", con);
            cmd.Parameters.AddWithValue("@modulo", m.Nome);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
