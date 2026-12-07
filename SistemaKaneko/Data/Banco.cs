using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Npgsql;

namespace SistemaKaneko.Data;

public class Banco(NpgsqlDataSource ds, AuthenticationStateProvider auth)
{
    // Mostrada quando o banco não responde (servidor fora do ar, túnel caído...).
    public const string MensagemSemBanco =
        "Não foi possível conectar ao banco de dados. Tente novamente em instantes.";

    // Executa a ação numa transação e avisa o banco quem é o usuário logado.
    // O trigger de auditoria lê 'app.current_user_id' para preencher
    // id_usuario_ultima_alteracao. O 'true' deixa o valor válido só nesta transação,
    // então ele não vaza para outro usuário que reutilize a conexão do pool.
    // Se a ação lançar exceção, o 'await using' da transação faz o rollback.
    public async Task<T> TransacaoAsync<T>(Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> acao)
    {
        var estado = await auth.GetAuthenticationStateAsync();
        var idUsuario = estado.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
        return await ExecutarAsync(idUsuario, acao);
    }

    // Auditoria em nome do usuário informado: só quando não há ninguém logado (recuperação de senha).
    public Task<T> TransacaoComoAsync<T>(int idUsuario, Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> acao) =>
        ExecutarAsync(idUsuario.ToString(), acao);

    public Task TransacaoComoAsync(int idUsuario, Func<NpgsqlConnection, NpgsqlTransaction, Task> acao) =>
        ExecutarAsync<bool>(idUsuario.ToString(), async (con, tx) =>
        {
            await acao(con, tx);
            return true;
        });

    private async Task<T> ExecutarAsync<T>(string idUsuario, Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> acao)
    {
        await using var con = await ds.OpenConnectionAsync();
        await using var tx = await con.BeginTransactionAsync();

        await DefinirUsuarioAsync(con, tx, idUsuario);

        var resultado = await acao(con, tx);
        await tx.CommitAsync();
        return resultado;
    }

    // Troca o autor da auditoria dentro da transação, quando ele só é conhecido depois de uma leitura.
    public static async Task DefinirUsuarioAsync(NpgsqlConnection con, NpgsqlTransaction tx, string idUsuario)
    {
        await using var cfg = new NpgsqlCommand(
            "SELECT set_config('app.current_user_id', @id, true)", con, tx);
        cfg.Parameters.AddWithValue("@id", idUsuario);
        await cfg.ExecuteNonQueryAsync();
    }

    // Id do usuário logado (claim NameIdentifier), ou null.
    public async Task<int?> UsuarioAtualAsync()
    {
        var estado = await auth.GetAuthenticationStateAsync();
        return int.TryParse(estado.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    }

    public Task TransacaoAsync(Func<NpgsqlConnection, NpgsqlTransaction, Task> acao) =>
        TransacaoAsync<bool>(async (con, tx) =>
        {
            await acao(con, tx);
            return true;
        });
}