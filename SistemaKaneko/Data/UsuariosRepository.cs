using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Data;

public class UsuariosRepository(NpgsqlDataSource db, Banco banco)
{
    public const int SenhaMinimo = 6;

    // BCrypt só considera os primeiros 72 bytes da senha.
    public const int SenhaMaximo = 72;

    // A senha (hash) nunca sai do repositório: não está no SELECT das consultas.
    private const string SelectBase = """
        SELECT u.id_usuario, u.usuario, u.email, u.ativo, u.id_funcionario,
               u.data_criacao, u.data_ultima_alteracao, u.id_usuario_ultima_alteracao,
               f.funcionario
          FROM usuarios u
          LEFT JOIN funcionarios f ON f.id_funcionario = u.id_funcionario
        """;

    // Devolve o usuário se o login e a senha conferirem; senão, null.
    public async Task<Usuarios?> AutenticarAsync(string usuario, string senhaDigitada)
    {
        await using var cmd = db.CreateCommand("""
            SELECT id_usuario, usuario, email, senha
              FROM usuarios
             WHERE lower(usuario) = lower(@usuario) AND ativo IS TRUE
            """);
        cmd.Parameters.AddWithValue("@usuario", usuario);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var hash = rd.GetString(rd.GetOrdinal("senha"));

        if (!SenhaConfere(senhaDigitada, hash)) return null;

        return new Usuarios
        {
            IdUsuario = rd.GetInt32(rd.GetOrdinal("id_usuario")),
            Usuario = rd.GetString(rd.GetOrdinal("usuario")),
            Email = rd.GetString(rd.GetOrdinal("email")),
            Ativo = true
            // Senha fica vazia de propósito: o hash não sai do repositório.
        };
    }

    public async Task<List<Usuarios>> ListarAsync()
    {
        var lista = new List<Usuarios>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
             ORDER BY u.id_usuario
            """);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Usuarios?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"""
            {SelectBase}
             WHERE u.id_usuario = @id
            """);
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    // Cadastra o usuário com a senha informada e as permissões, numa única transação.
    public async Task<Usuarios> InserirAsync(Usuarios u, string senha, IEnumerable<PermissoesUsuario> permissoes)
    {
        Normalizar(u);
        ValidarSenha(senha);
        var hash = BCrypt.Net.BCrypt.HashPassword(senha, 11);

        u.IdUsuario = await banco.TransacaoAsync(async (con, tx) =>
        {
            await TravarPermissoesAsync(con, tx);

            await using var cmd = new NpgsqlCommand("""
                INSERT INTO usuarios (usuario, email, senha, ativo, id_funcionario)
                VALUES (@usuario, @email, @senha, @ativo, @idFuncionario)
                RETURNING id_usuario;
                """, con, tx);

            Parametros(cmd, u);
            cmd.Parameters.AddWithValue("@senha", hash);
            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            var lista = permissoes.ToList();
            await PermissoesRepository.SalvarAsync(con, tx, id, lista);

            var depois = await PermissoesRepository.PermissoesDaListaAsync(con, tx, lista);
            var linhas = new List<string> { $"Usuário cadastrado ({(u.Ativo == true ? "ativo" : "inativo")})." };
            linhas.AddRange(PermissoesRepository.DescreverDiferencas(
                new Dictionary<string, List<string>>(), depois));
            await PermissoesRepository.RegistrarHistoricoAsync(con, tx, id, "CADASTRO",
                string.Join("\n", linhas), null, depois);

            return id;
        });

        return u;
    }

    // Atualiza o usuário e troca as permissões. novaSenha vazia mantém a senha atual.
    // Bloqueia: desativar o próprio usuário, tirar de si o acesso a Usuários e deixar o sistema
    // sem nenhum usuário ativo capaz de alterar usuários.
    public async Task AtualizarAsync(Usuarios u, string? novaSenha, IEnumerable<PermissoesUsuario> permissoes)
    {
        Normalizar(u);

        string? hash = null;
        if (!string.IsNullOrEmpty(novaSenha))
        {
            ValidarSenha(novaSenha);
            hash = BCrypt.Net.BCrypt.HashPassword(novaSenha, 11);
        }

        var lista = permissoes.ToList();
        var logado = await banco.UsuarioAtualAsync();

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await TravarPermissoesAsync(con, tx);

            // Trava o usuário e guarda os valores atuais para o histórico.
            string usuarioAntes, emailAntes;
            bool ativoAntes;
            int? funcionarioAntes;
            await using (var trava = new NpgsqlCommand("""
                SELECT usuario, email, ativo IS TRUE, id_funcionario
                  FROM usuarios WHERE id_usuario = @id FOR UPDATE
                """, con, tx))
            {
                trava.Parameters.AddWithValue("@id", u.IdUsuario);
                await using var rd = await trava.ExecuteReaderAsync();
                if (!await rd.ReadAsync())
                    throw new InvalidOperationException("Usuário não encontrado. Ele pode ter sido removido.");

                usuarioAntes = rd.GetString(0);
                emailAntes = rd.GetString(1);
                ativoAntes = rd.GetBoolean(2);
                funcionarioAntes = rd.IsDBNull(3) ? null : rd.GetInt32(3);
            }

            var permissoesAntes = await PermissoesRepository.PermissoesAtuaisAsync(con, tx, u.IdUsuario);

            if (logado == u.IdUsuario)
            {
                if (u.Ativo != true)
                    throw new InvalidOperationException("Você não pode desativar o seu próprio usuário.");

                var idModuloUsuarios = await IdModuloAsync(con, tx, ModulosSistema.Usuarios);
                var propria = lista.FirstOrDefault(p => p.IdModulo == idModuloUsuarios);
                if (propria is null || !propria.PodeEditar)
                    throw new InvalidOperationException(
                        "Você não pode remover do seu próprio usuário a permissão de alterar usuários.");
            }

            await using (var cmd = new NpgsqlCommand($"""
                UPDATE usuarios
                   SET usuario = @usuario,
                       email = @email,
                       ativo = @ativo,
                       id_funcionario = @idFuncionario
                       {(hash is null ? "" : ", senha = @senha")}
                 WHERE id_usuario = @id;
                """, con, tx))
            {
                Parametros(cmd, u);
                cmd.Parameters.AddWithValue("@id", u.IdUsuario);
                if (hash is not null) cmd.Parameters.AddWithValue("@senha", hash);
                await cmd.ExecuteNonQueryAsync();
            }

            await PermissoesRepository.SalvarAsync(con, tx, u.IdUsuario, lista);

            // Histórico: só grava se algo mudou.
            var permissoesDepois = await PermissoesRepository.PermissoesDaListaAsync(con, tx, lista);
            var linhas = new List<string>();
            if (usuarioAntes != u.Usuario) linhas.Add($"Usuário: {usuarioAntes} → {u.Usuario}");
            if (emailAntes != u.Email) linhas.Add($"E-mail: {emailAntes} → {u.Email}");
            if (ativoAntes != (u.Ativo == true)) linhas.Add(u.Ativo == true ? "Usuário reativado" : "Usuário desativado");
            if (funcionarioAntes != u.IdFuncionario)
                linhas.Add($"Funcionário: {await NomeFuncionarioAsync(con, tx, funcionarioAntes)} → {await NomeFuncionarioAsync(con, tx, u.IdFuncionario)}");
            if (hash is not null) linhas.Add("Senha redefinida");
            linhas.AddRange(PermissoesRepository.DescreverDiferencas(permissoesAntes, permissoesDepois));

            if (linhas.Count > 0)
            {
                await PermissoesRepository.RegistrarHistoricoAsync(con, tx, u.IdUsuario, "ALTERACAO",
                    string.Join("\n", linhas), permissoesAntes, permissoesDepois);
            }

            await using (var adm = new NpgsqlCommand("""
                SELECT EXISTS (
                    SELECT 1
                      FROM permissoes_usuarios p
                      JOIN modulos m  ON m.id_modulo = p.id_modulo
                      JOIN usuarios x ON x.id_usuario = p.id_usuario
                     WHERE m.modulo = @modulo
                       AND p.pode_pesquisar AND p.pode_editar
                       AND x.ativo IS TRUE)
                """, con, tx))
            {
                adm.Parameters.AddWithValue("@modulo", ModulosSistema.Usuarios);
                if (await adm.ExecuteScalarAsync() is not true)
                    throw new InvalidOperationException(
                        "É preciso manter ao menos um usuário ativo com permissão para alterar usuários.");
            }
        });
    }

    // Troca a senha do próprio usuário, conferindo a senha atual.
    public async Task AlterarSenhaAsync(int idUsuario, string senhaAtual, string novaSenha)
    {
        ValidarSenha(novaSenha);
        var hash = BCrypt.Net.BCrypt.HashPassword(novaSenha, 11);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            string? atual;
            await using (var sel = new NpgsqlCommand(
                "SELECT senha FROM usuarios WHERE id_usuario = @id AND ativo IS TRUE FOR UPDATE", con, tx))
            {
                sel.Parameters.AddWithValue("@id", idUsuario);
                atual = await sel.ExecuteScalarAsync() as string;
            }

            if (atual is null)
                throw new InvalidOperationException("Usuário não encontrado ou inativo.");

            if (!SenhaConfere(senhaAtual, atual))
                throw new InvalidOperationException("A senha atual não confere.");

            await using var upd = new NpgsqlCommand(
                "UPDATE usuarios SET senha = @senha WHERE id_usuario = @id", con, tx);
            upd.Parameters.AddWithValue("@senha", hash);
            upd.Parameters.AddWithValue("@id", idUsuario);
            await upd.ExecuteNonQueryAsync();

            await PermissoesRepository.RegistrarHistoricoAsync(con, tx, idUsuario, "SENHA",
                "Senha alterada pelo próprio usuário", null, null);
        });
    }

    private static async Task<string> NomeFuncionarioAsync(NpgsqlConnection con, NpgsqlTransaction tx, int? id)
    {
        if (id is null) return "(nenhum)";

        await using var cmd = new NpgsqlCommand(
            "SELECT funcionario FROM funcionarios WHERE id_funcionario = @id", con, tx);
        cmd.Parameters.AddWithValue("@id", id.Value);
        return await cmd.ExecuteScalarAsync() as string ?? $"#{id}";
    }

    private static bool SenhaConfere(string senha, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(senha, hash);
        }
        catch (Exception)
        {
            // Hash inválido no banco (senha antiga em texto ou de outro algoritmo):
            // trata como senha recusada. Essa senha precisa ser redefinida.
            return false;
        }
    }

    public static void ValidarSenha(string senha)
    {
        if (string.IsNullOrEmpty(senha) || senha.Length < SenhaMinimo)
            throw new InvalidOperationException($"A senha deve ter ao menos {SenhaMinimo} caracteres.");

        if (System.Text.Encoding.UTF8.GetByteCount(senha) > SenhaMaximo)
            throw new InvalidOperationException($"A senha deve ter no máximo {SenhaMaximo} caracteres.");
    }

    // Login e e-mail são gravados sem espaços nas pontas e em minúsculas (o login não diferencia maiúsculas).
    private static void Normalizar(Usuarios u)
    {
        u.Usuario = (u.Usuario ?? "").Trim().ToLowerInvariant();
        u.Email = (u.Email ?? "").Trim().ToLowerInvariant();
    }

    // Serializa as alterações de usuários/permissões, para a checagem "resta um administrador"
    // não ser furada por duas gravações simultâneas.
    private static async Task TravarPermissoesAsync(NpgsqlConnection con, NpgsqlTransaction tx)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('kerp.usuarios.permissoes'))", con, tx);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<int?> IdModuloAsync(NpgsqlConnection con, NpgsqlTransaction tx, string modulo)
    {
        await using var cmd = new NpgsqlCommand("SELECT id_modulo FROM modulos WHERE modulo = @modulo", con, tx);
        cmd.Parameters.AddWithValue("@modulo", modulo);
        return await cmd.ExecuteScalarAsync() as int?;
    }

    private static void Parametros(NpgsqlCommand cmd, Usuarios u)
    {
        cmd.Parameters.AddWithValue("@usuario", u.Usuario);
        cmd.Parameters.AddWithValue("@email", u.Email);
        cmd.Parameters.AddWithValue("@ativo", (object?)u.Ativo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idFuncionario", (object?)u.IdFuncionario ?? DBNull.Value);
    }

    private static Usuarios Mapear(NpgsqlDataReader rd)
    {
        var idFuncionario = rd.IsDBNull(rd.GetOrdinal("id_funcionario")) ? (int?)null : rd.GetInt32(rd.GetOrdinal("id_funcionario"));

        return new Usuarios
        {
            IdUsuario = rd.GetInt32(rd.GetOrdinal("id_usuario")),
            Usuario = rd.GetString(rd.GetOrdinal("usuario")),
            Email = rd.GetString(rd.GetOrdinal("email")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
            IdFuncionario = idFuncionario,
            DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
            DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
            IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
            Funcionario = idFuncionario is null || rd.IsDBNull(rd.GetOrdinal("funcionario")) ? null : new Funcionarios
            {
                IdFuncionario = idFuncionario.Value,
                Funcionario = rd.GetString(rd.GetOrdinal("funcionario"))
            }
        };
    }
}
