using System.ComponentModel.DataAnnotations;
using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public enum CadastroContato { Clientes, Fornecedores, Transportadores }

// E-mails e telefones de clientes, fornecedores e transportadores (scripts/contatos.sql).
// As colunas fone/email do cadastro guardam o principal; quem grava o cadastro chama Preparar (antes)
// e GravarAsync (depois do INSERT/UPDATE), na mesma transação.
public class ContatosRepository(NpgsqlDataSource db)
{
    public const int TamanhoEmail = 50;
    public const int TamanhoEmailSemScript = 30;
    public const int TamanhoContato = 30;

    public static readonly string[] TiposEmail = ["COMERCIAL", "FINANCEIRO", "COMPRAS", "VENDAS", "PESSOAL"];
    public static readonly string[] TiposTelefone = ["COMERCIAL", "RESIDENCIAL", "CELULAR", "WHATSAPP"];

    private static readonly EmailAddressAttribute FormatoEmail = new();

    private static (string Prefixo, string Id) Tabela(CadastroContato c) => c switch
    {
        CadastroContato.Clientes => ("clientes", "id_cliente"),
        CadastroContato.Fornecedores => ("fornecedores", "id_fornecedor"),
        _ => ("transportadores", "id_transportador")
    };

    private const string SqlInstalado = "SELECT to_regclass('public.clientes_emails') IS NOT NULL";

    public async Task<bool> InstaladoAsync()
    {
        await using var cmd = db.CreateCommand(SqlInstalado);
        return await cmd.ExecuteScalarAsync() is true;
    }

    private static async Task<bool> InstaladoAsync(NpgsqlConnection con, NpgsqlTransaction tx)
    {
        await using var cmd = new NpgsqlCommand(SqlInstalado, con, tx);
        return await cmd.ExecuteScalarAsync() is true;
    }

    // Contatos do cadastro, principal primeiro. Null se o script ainda não foi rodado.
    public async Task<(List<EmailContato> Emails, List<TelefoneContato> Telefones)?> ListarAsync(CadastroContato cadastro, int id)
    {
        if (!await InstaladoAsync()) return null;

        var (prefixo, colunaId) = Tabela(cadastro);
        var emails = new List<EmailContato>();
        var telefones = new List<TelefoneContato>();

        await using (var cmd = db.CreateCommand($"""
            SELECT sequencia, email, tipo, contato, principal
              FROM {prefixo}_emails WHERE {colunaId} = @id
             ORDER BY principal DESC, sequencia
            """))
        {
            cmd.Parameters.AddWithValue("@id", id);
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
                emails.Add(new EmailContato
                {
                    Sequencia = rd.GetInt16(0),
                    Email = rd.GetString(1),
                    Tipo = rd.GetString(2),
                    Contato = rd.IsDBNull(3) ? null : rd.GetString(3),
                    Principal = rd.GetBoolean(4)
                });
        }

        await using (var cmd = db.CreateCommand($"""
            SELECT sequencia, fone, tipo, contato, principal
              FROM {prefixo}_telefones WHERE {colunaId} = @id
             ORDER BY principal DESC, sequencia
            """))
        {
            cmd.Parameters.AddWithValue("@id", id);
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
                telefones.Add(new TelefoneContato
                {
                    Sequencia = rd.GetInt16(0),
                    Fone = rd.GetString(1),
                    Tipo = rd.GetString(2),
                    Contato = rd.IsDBNull(3) ? null : rd.GetString(3),
                    Principal = rd.GetBoolean(4)
                });
        }

        return (emails, telefones);
    }

    // Arruma os valores (e-mail minúsculo, telefone só dígitos, contato maiúsculo), garante um único
    // principal de cada (o marcado, ou o primeiro) e devolve o principal, para as colunas fone/email.
    public static (string? Email, string? Fone) Preparar(List<EmailContato> emails, List<TelefoneContato> telefones)
    {
        foreach (var e in emails)
        {
            e.Email = (e.Email ?? "").Trim().ToLowerInvariant();
            e.Contato = Texto.Nulo(e.Contato)?.ToUpperInvariant();
        }

        foreach (var t in telefones)
        {
            t.Fone = Documentos.Digitos(t.Fone);
            t.Contato = Texto.Nulo(t.Contato)?.ToUpperInvariant();
        }

        var email = UmPrincipal(emails, e => e.Principal, (e, v) => e.Principal = v);
        var fone = UmPrincipal(telefones, t => t.Principal, (t, v) => t.Principal = v);

        return (email?.Email, fone?.Fone);
    }

    private static T? UmPrincipal<T>(List<T> lista, Func<T, bool> ehPrincipal, Action<T, bool> marcar) where T : class
    {
        var principal = lista.FirstOrDefault(ehPrincipal) ?? lista.FirstOrDefault();
        foreach (var item in lista)
            marcar(item, ReferenceEquals(item, principal));
        return principal;
    }

    // Para os repositórios dos cadastros, antes da transação: null se os contatos não vieram (não mexe);
    // senão prepara, valida (InvalidOperationException) e devolve o principal para as colunas fone/email.
    public static (string? Email, string? Fone)? PrepararCadastro(List<EmailContato>? emails, List<TelefoneContato>? telefones)
    {
        if (emails is null || telefones is null) return null;

        var principal = Preparar(emails, telefones);
        if (Validar(emails, telefones) is { } erro)
            throw new InvalidOperationException(erro);

        return principal;
    }

    // Primeira regra violada (mensagem para o usuário), ou null. Chamar depois de Preparar.
    public static string? Validar(List<EmailContato> emails, List<TelefoneContato> telefones, int tamanhoEmail = TamanhoEmail)
    {
        foreach (var e in emails)
        {
            if (e.Email.Length == 0) return "Informe o e-mail ou remova a linha vazia.";
            if (e.Email.Length > tamanhoEmail) return $"O e-mail {e.Email} passa de {tamanhoEmail} caracteres.";
            if (!FormatoEmail.IsValid(e.Email)) return $"E-mail inválido: {e.Email}.";
            if (!TiposEmail.Contains(e.Tipo)) return "Selecione o tipo do e-mail.";
            if (e.Contato?.Length > TamanhoContato) return $"O nome do contato aceita até {TamanhoContato} caracteres.";
        }

        foreach (var t in telefones)
        {
            if (t.Fone.Length == 0) return "Informe o telefone ou remova a linha vazia.";
            if (t.Fone.Length is not (10 or 11)) return $"Telefone inválido: {Documentos.FormatarFone(t.Fone)} (informe DDD + número).";
            if (!TiposTelefone.Contains(t.Tipo)) return "Selecione o tipo do telefone.";
            if (t.Contato?.Length > TamanhoContato) return $"O nome do contato aceita até {TamanhoContato} caracteres.";
        }

        if (emails.GroupBy(e => e.Email).FirstOrDefault(g => g.Count() > 1) is { } emailRepetido)
            return $"O e-mail {emailRepetido.Key} foi informado mais de uma vez.";

        if (telefones.GroupBy(t => t.Fone).FirstOrDefault(g => g.Count() > 1) is { } foneRepetido)
            return $"O telefone {Documentos.FormatarFone(foneRepetido.Key)} foi informado mais de uma vez.";

        return null;
    }

    // Substitui os contatos do cadastro. Sem o script, não grava (só o principal fica nas colunas
    // fone/email) e recusa mais de um de cada, para não perder dados calado.
    public static async Task GravarAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, CadastroContato cadastro, int id,
        List<EmailContato> emails, List<TelefoneContato> telefones)
    {
        if (!await InstaladoAsync(con, tx))
        {
            if (emails.Count > 1 || telefones.Count > 1)
                throw new InvalidOperationException(
                    "Vários e-mails e telefones ainda não estão disponíveis no banco (rode scripts/contatos.sql).");
            return;
        }

        var (prefixo, colunaId) = Tabela(cadastro);

        foreach (var tabela in new[] { $"{prefixo}_emails", $"{prefixo}_telefones" })
        {
            await using var del = new NpgsqlCommand($"DELETE FROM {tabela} WHERE {colunaId} = @id;", con, tx);
            del.Parameters.AddWithValue("@id", id);
            await del.ExecuteNonQueryAsync();
        }

        short seq = 0;
        foreach (var e in emails)
        {
            e.Sequencia = ++seq;
            await using var cmd = new NpgsqlCommand($"""
                INSERT INTO {prefixo}_emails ({colunaId}, sequencia, email, tipo, contato, principal)
                VALUES (@id, @seq, @valor, @tipo, @contato, @principal);
                """, con, tx);
            Parametros(cmd, id, seq, e.Email, e.Tipo, e.Contato, e.Principal);
            await cmd.ExecuteNonQueryAsync();
        }

        seq = 0;
        foreach (var t in telefones)
        {
            t.Sequencia = ++seq;
            await using var cmd = new NpgsqlCommand($"""
                INSERT INTO {prefixo}_telefones ({colunaId}, sequencia, fone, tipo, contato, principal)
                VALUES (@id, @seq, @valor, @tipo, @contato, @principal);
                """, con, tx);
            Parametros(cmd, id, seq, t.Fone, t.Tipo, t.Contato, t.Principal);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static void Parametros(NpgsqlCommand cmd, int id, short seq, string valor, string tipo, string? contato, bool principal)
    {
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@seq", seq);
        cmd.Parameters.AddWithValue("@valor", valor);
        cmd.Parameters.AddWithValue("@tipo", tipo);
        cmd.Parameters.AddWithValue("@contato", (object?)contato ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@principal", principal);
    }
}
