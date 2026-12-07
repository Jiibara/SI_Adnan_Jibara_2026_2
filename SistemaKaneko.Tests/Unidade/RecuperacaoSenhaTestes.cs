using Microsoft.Extensions.Time.Testing;
using SistemaKaneko.Notificacoes;
using SistemaKaneko.Seguranca;

namespace SistemaKaneko.Tests.Unidade;

public class RecuperacaoSenhaTestes
{
    [Fact]
    public void Token_gerado_tem_43_caracteres_seguros_para_URL_e_hash_SHA256()
    {
        var (token, hash) = TokenRecuperacao.Gerar();

        Assert.Equal(TokenRecuperacao.Tamanho, token.Length);
        Assert.True(TokenRecuperacao.FormatoValido(token));
        Assert.Equal(Uri.EscapeDataString(token), token);
        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.Equal(hash, TokenRecuperacao.Hash(token));
    }

    [Fact]
    public void Tokens_sao_diferentes_a_cada_geracao()
    {
        var tokens = Enumerable.Range(0, 200).Select(_ => TokenRecuperacao.Gerar().Token).ToHashSet();
        Assert.Equal(200, tokens.Count);
    }

    [Fact]
    public void Hash_e_deterministico_e_nao_contem_o_token()
    {
        var (token, _) = TokenRecuperacao.Gerar();
        Assert.Equal(TokenRecuperacao.Hash(token), TokenRecuperacao.Hash(token));
        Assert.NotEqual(TokenRecuperacao.Hash(token), TokenRecuperacao.Hash(token[..^1] + (token[^1] == 'A' ? 'B' : 'A')));
        Assert.DoesNotContain(token, TokenRecuperacao.Hash(token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("curto")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA+")]   // 43, mas com caractere fora do Base64 URL
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]  // 44
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA'")]
    public void Formato_invalido_e_recusado(string? token) =>
        Assert.False(TokenRecuperacao.FormatoValido(token));

    private static readonly DateTime Agora = new(2026, 12, 2, 10, 0, 0);

    [Fact]
    public void Token_dentro_da_validade_e_nao_usado_e_valido() =>
        Assert.Equal(SituacaoToken.Valido, TokenRecuperacao.Avaliar(Agora.AddMinutes(1), null, null, Agora));

    [Fact]
    public void Token_vencido_esta_expirado()
    {
        Assert.Equal(SituacaoToken.Expirado, TokenRecuperacao.Avaliar(Agora.AddSeconds(-1), null, null, Agora));
        Assert.Equal(SituacaoToken.Expirado, TokenRecuperacao.Avaliar(Agora, null, null, Agora));
    }

    [Fact]
    public void Token_usado_ou_invalidado_conta_como_usado_mesmo_dentro_da_validade()
    {
        Assert.Equal(SituacaoToken.Usado, TokenRecuperacao.Avaliar(Agora.AddMinutes(10), Agora.AddMinutes(-1), null, Agora));
        Assert.Equal(SituacaoToken.Usado, TokenRecuperacao.Avaliar(Agora.AddMinutes(10), null, Agora.AddMinutes(-1), Agora));
        // Usado e depois vencido: "usado" tem prioridade (a mensagem é a mais útil).
        Assert.Equal(SituacaoToken.Usado, TokenRecuperacao.Avaliar(Agora.AddMinutes(-10), Agora.AddMinutes(-20), null, Agora));
    }

    [Fact]
    public void Cada_situacao_invalida_tem_mensagem_e_a_valida_nao()
    {
        Assert.Null(TokenRecuperacao.Mensagem(SituacaoToken.Valido));
        Assert.Equal("Este link expirou. Solicite um novo link de recuperação.", TokenRecuperacao.Mensagem(SituacaoToken.Expirado));
        Assert.Equal("Este link já foi utilizado. Solicite um novo link de recuperação.", TokenRecuperacao.Mensagem(SituacaoToken.Usado));
        Assert.Equal("Link de recuperação inválido. Solicite um novo link de recuperação.", TokenRecuperacao.Mensagem(SituacaoToken.Invalido));
    }

    [Fact]
    public void Limite_por_chave_bloqueia_ao_atingir_o_maximo_e_libera_depois_da_janela()
    {
        var relogio = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
        var limite = new LimiteTentativas(relogio);
        var janela = TimeSpan.FromHours(1);

        Assert.True(limite.Permitir("ip1", 2, janela));
        Assert.True(limite.Permitir("ip1", 2, janela));
        Assert.False(limite.Permitir("ip1", 2, janela));
        Assert.True(limite.Permitir("ip2", 2, janela));   // outra chave, outro limite

        relogio.Advance(TimeSpan.FromMinutes(59));
        Assert.False(limite.Permitir("ip1", 2, janela));

        relogio.Advance(TimeSpan.FromMinutes(1));
        Assert.True(limite.Permitir("ip1", 2, janela));
    }

    [Fact]
    public void Link_aponta_para_redefinirsenha_com_o_token()
    {
        Assert.Equal("https://kerp.exemplo/redefinirsenha?token=abc_-1",
            RecuperacaoSenhaService.MontarLink("https://kerp.exemplo/", "abc_-1"));
    }

    [Fact]
    public void Email_traz_o_link_a_validade_e_escapa_HTML()
    {
        var (assunto, texto, html) = RecuperacaoSenhaService.MontarEmail("<joao>", "http://x/redefinirsenha?token=t&a=1", 30);

        Assert.Equal("KERP - Redefinição de senha", assunto);
        Assert.Contains("http://x/redefinirsenha?token=t&a=1", texto);
        Assert.Contains("30 minutos", texto);
        Assert.Contains("&lt;joao&gt;", html);
        Assert.Contains("token=t&amp;a=1", html);
        Assert.DoesNotContain("<joao>", html);
    }
}
