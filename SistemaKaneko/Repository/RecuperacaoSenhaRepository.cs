using Npgsql;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Data;

// O token em texto só existe aqui, para ir no link do e-mail; no banco fica o hash.
public record PedidoRecuperacao(int IdUsuario, string Usuario, string Email, string Token);

// Recuperação de senha por e-mail (scripts/recuperacao-senha.sql). Sem ninguém logado,
// a auditoria é gravada em nome do próprio dono do token.
public class RecuperacaoSenhaRepository(NpgsqlDataSource db, Banco banco)
{
    // Cria um token para o usuário ativo com esse e-mail (só o e-mail; o login não é aceito),
    // respeitando o limite por hora. O e-mail é único, então a lista tem no máximo um pedido.
    // Devolve só os pedidos criados; a tela não deve revelar se a lista veio vazia.
    public async Task<List<PedidoRecuperacao>> SolicitarAsync(
        string email, string? ip, int validadeMinutos, int maximoPorUsuarioHora)
    {
        var pedidos = new List<PedidoRecuperacao>();
        var chave = (email ?? "").Trim();
        if (chave.Length == 0 || chave.Length > 100) return pedidos;

        var usuarios = new List<(int Id, string Usuario, string Email)>();
        await using (var cmd = db.CreateCommand("""
            SELECT id_usuario, usuario, email
              FROM usuarios
             WHERE ativo IS TRUE
               AND lower(email) = lower(@chave)
            """))
        {
            cmd.Parameters.AddWithValue("@chave", chave);
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
                usuarios.Add((rd.GetInt32(0), rd.GetString(1), rd.GetString(2)));
        }

        foreach (var u in usuarios)
        {
            if (string.IsNullOrWhiteSpace(u.Email)) continue;

            var (token, hash) = TokenRecuperacao.Gerar();
            var criado = await banco.TransacaoComoAsync(u.Id, async (con, tx) =>
            {
                // Trava o usuário: dois pedidos simultâneos não furam o limite por hora.
                await using (var trava = new NpgsqlCommand(
                    "SELECT 1 FROM usuarios WHERE id_usuario = @id AND ativo IS TRUE FOR UPDATE", con, tx))
                {
                    trava.Parameters.AddWithValue("@id", u.Id);
                    if (await trava.ExecuteScalarAsync() is null) return false;
                }

                await using (var conta = new NpgsqlCommand("""
                    SELECT count(*) FROM recuperacao_senha
                     WHERE id_usuario = @id AND data_criacao > LOCALTIMESTAMP - interval '1 hour'
                    """, con, tx))
                {
                    conta.Parameters.AddWithValue("@id", u.Id);
                    if (Convert.ToInt32(await conta.ExecuteScalarAsync()) >= maximoPorUsuarioHora) return false;
                }

                await using var ins = new NpgsqlCommand("""
                    INSERT INTO recuperacao_senha (id_usuario, token_hash, expira_em, ip_solicitante)
                    VALUES (@id, @hash, LOCALTIMESTAMP + make_interval(mins => @minutos), @ip)
                    """, con, tx);
                ins.Parameters.AddWithValue("@id", u.Id);
                ins.Parameters.AddWithValue("@hash", hash);
                ins.Parameters.AddWithValue("@minutos", validadeMinutos);
                ins.Parameters.AddWithValue("@ip", (object?)Limitar(ip, 45) ?? DBNull.Value);
                await ins.ExecuteNonQueryAsync();
                return true;
            });

            if (criado) pedidos.Add(new PedidoRecuperacao(u.Id, u.Usuario, u.Email, token));
        }

        return pedidos;
    }

    public async Task<SituacaoToken> ValidarAsync(string? token)
    {
        if (!TokenRecuperacao.FormatoValido(token)) return SituacaoToken.Invalido;

        await using var cmd = db.CreateCommand($"{SelectToken}");
        cmd.Parameters.AddWithValue("@hash", TokenRecuperacao.Hash(token!));
        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Avaliar(rd).Situacao : SituacaoToken.Invalido;
    }

    // Troca a senha, marca o token como usado e invalida os outros pendentes, numa transação
    // com o token travado (não pode ser usado duas vezes ao mesmo tempo).
    public async Task RedefinirAsync(string? token, string novaSenha)
    {
        if (!TokenRecuperacao.FormatoValido(token))
            throw new InvalidOperationException(TokenRecuperacao.Mensagem(SituacaoToken.Invalido));

        UsuariosRepository.ValidarSenha(novaSenha);
        var hashSenha = BCrypt.Net.BCrypt.HashPassword(novaSenha, 11);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            int idRecuperacao, idUsuario;
            await using (var sel = new NpgsqlCommand($"{SelectToken} FOR UPDATE OF r, u", con, tx))
            {
                sel.Parameters.AddWithValue("@hash", TokenRecuperacao.Hash(token!));
                await using var rd = await sel.ExecuteReaderAsync();
                if (!await rd.ReadAsync())
                    throw new InvalidOperationException(TokenRecuperacao.Mensagem(SituacaoToken.Invalido));

                var (situacao, idR, idU) = Avaliar(rd);
                if (situacao != SituacaoToken.Valido)
                    throw new InvalidOperationException(TokenRecuperacao.Mensagem(situacao));
                idRecuperacao = idR;
                idUsuario = idU;
            }

            // Sem login: o autor da alteração (auditoria e histórico) é o próprio dono do token.
            await Banco.DefinirUsuarioAsync(con, tx, idUsuario.ToString());

            await using (var upd = new NpgsqlCommand(
                "UPDATE usuarios SET senha = @senha WHERE id_usuario = @id", con, tx))
            {
                upd.Parameters.AddWithValue("@senha", hashSenha);
                upd.Parameters.AddWithValue("@id", idUsuario);
                await upd.ExecuteNonQueryAsync();
            }

            await using (var usado = new NpgsqlCommand("""
                UPDATE recuperacao_senha SET usado_em = LOCALTIMESTAMP WHERE id_recuperacao = @id;
                UPDATE recuperacao_senha SET invalidado_em = LOCALTIMESTAMP
                 WHERE id_usuario = @usuario AND id_recuperacao <> @id
                   AND usado_em IS NULL AND invalidado_em IS NULL;
                """, con, tx))
            {
                usado.Parameters.AddWithValue("@id", idRecuperacao);
                usado.Parameters.AddWithValue("@usuario", idUsuario);
                await usado.ExecuteNonQueryAsync();
            }

            await PermissoesRepository.RegistrarHistoricoAsync(con, tx, idUsuario, "SENHA",
                "Senha redefinida pelo próprio usuário (recuperação por e-mail)", null, null);
        });
    }

    // Usuário inativo é tratado como token inexistente (não entra, não troca a senha).
    private const string SelectToken = """
        SELECT r.id_recuperacao, r.id_usuario, r.expira_em, r.usado_em, r.invalidado_em, LOCALTIMESTAMP AS agora
          FROM recuperacao_senha r
          JOIN usuarios u ON u.id_usuario = r.id_usuario AND u.ativo IS TRUE
         WHERE r.token_hash = @hash
        """;

    private static (SituacaoToken Situacao, int IdRecuperacao, int IdUsuario) Avaliar(NpgsqlDataReader rd)
    {
        var situacao = TokenRecuperacao.Avaliar(
            rd.GetDateTime(rd.GetOrdinal("expira_em")),
            rd.IsDBNull(rd.GetOrdinal("usado_em")) ? null : rd.GetDateTime(rd.GetOrdinal("usado_em")),
            rd.IsDBNull(rd.GetOrdinal("invalidado_em")) ? null : rd.GetDateTime(rd.GetOrdinal("invalidado_em")),
            rd.GetDateTime(rd.GetOrdinal("agora")));
        return (situacao, rd.GetInt32(rd.GetOrdinal("id_recuperacao")), rd.GetInt32(rd.GetOrdinal("id_usuario")));
    }

    private static string? Limitar(string? texto, int tamanho) =>
        string.IsNullOrEmpty(texto) ? null : texto.Length <= tamanho ? texto : texto[..tamanho];
}
