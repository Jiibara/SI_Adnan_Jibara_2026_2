using System.Security.Cryptography;
using System.Text;

namespace SistemaKaneko.Seguranca;

public enum SituacaoToken
{
    Valido,
    Invalido,   // não existe, formato errado ou usuário inativo
    Expirado,
    Usado       // usado, ou invalidado porque outro token do usuário foi usado
}

// Token de uso único da recuperação de senha: 32 bytes aleatórios em Base64 URL (43 caracteres, vai no link).
// No banco fica só o SHA-256 em hexadecimal. SHA-256 basta (sem BCrypt): o token já tem 256 bits de entropia.
public static class TokenRecuperacao
{
    public const int Bytes = 32;
    public const int Tamanho = 43;

    public static (string Token, string Hash) Gerar()
    {
        var token = Base64Url(RandomNumberGenerator.GetBytes(Bytes));
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token))).ToLowerInvariant();

    public static bool FormatoValido(string? token) =>
        token is { Length: Tamanho } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    // As datas vêm do relógio do banco (LOCALTIMESTAMP), não do servidor da aplicação.
    public static SituacaoToken Avaliar(DateTime expiraEm, DateTime? usadoEm, DateTime? invalidadoEm, DateTime agora)
    {
        if (usadoEm is not null || invalidadoEm is not null) return SituacaoToken.Usado;
        if (agora >= expiraEm) return SituacaoToken.Expirado;
        return SituacaoToken.Valido;
    }

    public static string? Mensagem(SituacaoToken situacao) => situacao switch
    {
        SituacaoToken.Valido => null,
        SituacaoToken.Expirado => "Este link expirou. Solicite um novo link de recuperação.",
        SituacaoToken.Usado => "Este link já foi utilizado. Solicite um novo link de recuperação.",
        _ => "Link de recuperação inválido. Solicite um novo link de recuperação."
    };

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
