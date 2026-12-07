using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace SistemaKaneko.Notificacoes;

// Seção "Email" do appsettings. A senha não vai no appsettings commitado:
// user-secrets (Email:Senha) no desenvolvimento ou variável de ambiente Email__Senha no servidor.
public class OpcoesEmail
{
    public const string Secao = "Email";

    public string Host { get; set; } = "";
    public int Porta { get; set; } = 587;
    public string Usuario { get; set; } = "";       // vazio = SMTP sem autenticação (smtp4dev/Papercut)
    public string Senha { get; set; } = "";
    public string Remetente { get; set; } = "";
    public string NomeRemetente { get; set; } = "KERP";
    public bool Ssl { get; set; } = true;           // SSL direto na 465, STARTTLS obrigatório nas outras
    public string Pasta { get; set; } = "";         // se preenchida, grava .eml aqui em vez de enviar
}

public interface IEnvioEmail
{
    Task EnviarAsync(string para, string nome, string assunto, string texto, string html, CancellationToken ct = default);
}

public class EnvioEmailSmtp(IOptionsMonitor<OpcoesEmail> opcoes, IHostEnvironment ambiente, ILogger<EnvioEmailSmtp> log) : IEnvioEmail
{
    public async Task EnviarAsync(string para, string nome, string assunto, string texto, string html, CancellationToken ct = default)
    {
        var o = opcoes.CurrentValue;

        if (string.IsNullOrWhiteSpace(o.Pasta) && string.IsNullOrWhiteSpace(o.Host))
            throw new InvalidOperationException("E-mail não configurado: preencha a seção \"Email\" do appsettings (Host ou Pasta).");
        if (string.IsNullOrWhiteSpace(o.Remetente))
            throw new InvalidOperationException("E-mail não configurado: preencha \"Email:Remetente\".");

        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(o.NomeRemetente, o.Remetente));
        msg.To.Add(new MailboxAddress(nome, para));
        msg.Subject = assunto;
        msg.Body = new BodyBuilder { TextBody = texto, HtmlBody = html }.ToMessageBody();

        if (!string.IsNullOrWhiteSpace(o.Pasta))
        {
            var pasta = Path.Combine(ambiente.ContentRootPath, o.Pasta);
            Directory.CreateDirectory(pasta);
            var arquivo = Path.Combine(pasta, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml");
            await msg.WriteToAsync(arquivo, ct);
            log.LogInformation("E-mail \"{Assunto}\" gravado em {Arquivo}", assunto, arquivo);
            return;
        }

        var seguranca = !o.Ssl ? SecureSocketOptions.None
            : o.Porta == 465 ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        using var smtp = new SmtpClient { Timeout = 30_000 };
        await smtp.ConnectAsync(o.Host, o.Porta, seguranca, ct);
        if (!string.IsNullOrEmpty(o.Usuario))
            await smtp.AuthenticateAsync(o.Usuario, o.Senha, ct);
        await smtp.SendAsync(new SendRequest(msg), ct);
        await smtp.DisconnectAsync(true, ct);

        log.LogInformation("E-mail \"{Assunto}\" enviado por {Host}:{Porta}", assunto, o.Host, o.Porta);
    }
}
