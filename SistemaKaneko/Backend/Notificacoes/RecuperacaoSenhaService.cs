using System.Net;
using Microsoft.Extensions.Options;
using SistemaKaneko.Data;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Notificacoes;

// Seção "RecuperacaoSenha" do appsettings.
public class OpcoesRecuperacaoSenha
{
    public const string Secao = "RecuperacaoSenha";

    // Endereço do sistema no link do e-mail. Obrigatório fora de Development:
    // sem ele o link usaria o Host da requisição, que quem pede pode forjar.
    public string UrlBase { get; set; } = "";
    public int ValidadeMinutos { get; set; } = 30;
    public int MaximoPorUsuarioHora { get; set; } = 3;
    public int MaximoPorIpHora { get; set; } = 10;
}

// "Esqueceu a senha?": aplica os limites, cria os tokens e envia os e-mails.
public class RecuperacaoSenhaService(
    RecuperacaoSenhaRepository repo,
    IEnvioEmail email,
    LimiteTentativas limite,
    IOptions<OpcoesRecuperacaoSenha> opcoes,
    IHostEnvironment ambiente,
    ILogger<RecuperacaoSenhaService> log)
{
    public const string MensagemLimite =
        "Limite de pedidos atingido. Aguarde e tente novamente mais tarde ou use o link do último e-mail recebido.";

    public int ValidadeMinutos => opcoes.Value.ValidadeMinutos;

    // Devolve false quando passou do limite (a tela mostra MensagemLimite). Nos demais casos
    // (usuário inexistente, inativo, falha no envio) devolve true e a tela mostra a mensagem genérica.
    public async Task<bool> SolicitarAsync(string emailDigitado, string? ip, string urlBaseRequisicao)
    {
        var o = opcoes.Value;
        var janela = TimeSpan.FromHours(1);

        if (!limite.Permitir("ip:" + (ip ?? "?"), o.MaximoPorIpHora, janela))
        {
            log.LogWarning("Recuperação de senha: limite por IP atingido ({Ip}).", ip);
            return false;
        }

        // Conta pelo e-mail digitado, exista ou não o usuário: o aviso de limite não revela
        // quem está cadastrado. A contagem no banco (por usuário) continua valendo como reserva.
        if (!limite.Permitir("alvo:" + (emailDigitado ?? "").Trim().ToLowerInvariant(), o.MaximoPorUsuarioHora, janela))
            return false;

        var urlBase = o.UrlBase;
        if (string.IsNullOrWhiteSpace(urlBase))
        {
            if (!ambiente.IsDevelopment())
            {
                log.LogError("Recuperação de senha: configure RecuperacaoSenha:UrlBase; nenhum e-mail foi enviado.");
                return true;
            }
            urlBase = urlBaseRequisicao;
        }

        List<PedidoRecuperacao> pedidos;
        try
        {
            pedidos = await repo.SolicitarAsync(emailDigitado ?? "", ip, o.ValidadeMinutos, o.MaximoPorUsuarioHora);
        }
        catch (Exception ex)
        {
            // Ex.: scripts/recuperacao-senha.sql ainda não aplicado. A tela responde igual.
            log.LogError(ex, "Recuperação de senha: falha ao registrar o pedido.");
            return true;
        }

        foreach (var p in pedidos)
        {
            var (assunto, texto, html) = MontarEmail(p.Usuario, MontarLink(urlBase, p.Token), o.ValidadeMinutos);

            // Em segundo plano: o tempo de resposta não denuncia se o usuário existe
            // nem fica esperando o servidor SMTP.
            _ = Task.Run(async () =>
            {
                try
                {
                    await email.EnviarAsync(p.Email, p.Usuario, assunto, texto, html);
                }
                catch (Exception ex)
                {
                    log.LogError(ex, "Recuperação de senha: falha ao enviar o e-mail do usuário {IdUsuario}.", p.IdUsuario);
                }
            });
        }

        return true;
    }

    public static string MontarLink(string urlBase, string token) =>
        $"{urlBase.TrimEnd('/')}/redefinirsenha?token={Uri.EscapeDataString(token)}";

    public static (string Assunto, string Texto, string Html) MontarEmail(string usuario, string link, int minutos)
    {
        const string assunto = "KERP - Redefinição de senha";

        var texto = $"""
            Olá, {usuario}.

            Recebemos um pedido para redefinir a senha do seu usuário no KERP.
            Para criar uma nova senha, abra o link abaixo (válido por {minutos} minutos e por um único uso):

            {link}

            Se você não fez esse pedido, ignore este e-mail: sua senha continua a mesma.
            """;

        var u = WebUtility.HtmlEncode(usuario);
        var l = WebUtility.HtmlEncode(link);
        var html = $"""
            <p>Olá, {u}.</p>
            <p>Recebemos um pedido para redefinir a senha do seu usuário no KERP.
               Para criar uma nova senha, clique no botão abaixo (válido por {minutos} minutos e por um único uso):</p>
            <p><a href="{l}" style="display:inline-block;padding:10px 18px;background:#1f5fa8;color:#fff;text-decoration:none;border-radius:4px">Criar nova senha</a></p>
            <p>Se o botão não funcionar, copie este endereço no navegador:<br>{l}</p>
            <p>Se você não fez esse pedido, ignore este e-mail: sua senha continua a mesma.</p>
            """;

        return (assunto, texto, html);
    }
}
