using SistemaKaneko.Data;
using SistemaKaneko.Models;

namespace SistemaKaneko.Tests.Unidade;

// Regras dos vários e-mails e telefones (ContatosRepository.Preparar / Validar), sem banco.
public class ContatosTestes
{
    private static EmailContato Email(string email, bool principal = false) => new() { Email = email, Principal = principal };
    private static TelefoneContato Fone(string fone, bool principal = false) => new() { Fone = fone, Principal = principal };

    [Fact]
    public void Preparar_normaliza_e_devolve_o_principal_marcado()
    {
        List<EmailContato> emails = [Email(" Vendas@Loja.com "), Email("financeiro@loja.com", principal: true)];
        List<TelefoneContato> fones = [Fone("(45) 99999-1234"), Fone("(45) 3222-1111", principal: true)];

        var (email, fone) = ContatosRepository.Preparar(emails, fones);

        Assert.Equal("financeiro@loja.com", email);
        Assert.Equal("4532221111", fone);
        Assert.Equal("vendas@loja.com", emails[0].Email);
        Assert.Equal("45999991234", fones[0].Fone);
        Assert.Single(emails, e => e.Principal);
        Assert.Single(fones, t => t.Principal);
    }

    [Fact]
    public void Preparar_sem_principal_usa_o_primeiro_e_com_dois_fica_so_um()
    {
        List<EmailContato> emails = [Email("a@x.com"), Email("b@x.com")];
        List<TelefoneContato> fones = [Fone("4532221111", true), Fone("4532221112", true)];

        var (email, fone) = ContatosRepository.Preparar(emails, fones);

        Assert.Equal("a@x.com", email);
        Assert.Equal("4532221111", fone);
        Assert.True(emails[0].Principal);
        Assert.False(fones[1].Principal);
    }

    [Fact]
    public void Preparar_sem_contatos_devolve_nulos()
    {
        Assert.Equal((null, null), ContatosRepository.Preparar([], []));
    }

    [Theory]
    [InlineData("sem-arroba", "E-mail inválido: sem-arroba.")]
    [InlineData("", "Informe o e-mail ou remova a linha vazia.")]
    [InlineData("um.nome.de.email.bem.comprido.demais.para.caber@empresa.com.br",
                "O e-mail um.nome.de.email.bem.comprido.demais.para.caber@empresa.com.br passa de 50 caracteres.")]
    public void Validar_recusa_email_invalido(string email, string mensagem)
    {
        List<EmailContato> emails = [Email(email)];
        ContatosRepository.Preparar(emails, []);

        Assert.Equal(mensagem, ContatosRepository.Validar(emails, []));
    }

    [Fact]
    public void Validar_usa_o_tamanho_informado()
    {
        List<EmailContato> emails = [Email("trinta.e.um.caracteres@loja.com")];
        ContatosRepository.Preparar(emails, []);

        Assert.Null(ContatosRepository.Validar(emails, []));
        Assert.NotNull(ContatosRepository.Validar(emails, [], ContatosRepository.TamanhoEmailSemScript));
    }

    [Theory]
    [InlineData("3222-1111")]
    [InlineData("045999991234")]
    public void Validar_recusa_telefone_sem_ddd_ou_longo(string fone)
    {
        List<TelefoneContato> fones = [Fone(fone)];
        ContatosRepository.Preparar([], fones);

        Assert.StartsWith("Telefone inválido", ContatosRepository.Validar([], fones));
    }

    [Fact]
    public void Validar_recusa_repetidos_mesmo_com_formatos_diferentes()
    {
        List<EmailContato> emails = [Email("a@x.com"), Email(" A@X.COM")];
        List<TelefoneContato> fones = [Fone("(45) 3222-1111"), Fone("4532221111")];
        ContatosRepository.Preparar(emails, fones);

        Assert.Equal("O e-mail a@x.com foi informado mais de uma vez.", ContatosRepository.Validar(emails, []));
        Assert.Equal("O telefone (45) 3222-1111 foi informado mais de uma vez.", ContatosRepository.Validar([], fones));
    }

    [Fact]
    public void Validar_recusa_tipo_fora_da_lista()
    {
        List<TelefoneContato> fones = [new() { Fone = "4532221111", Tipo = "FAX" }];
        ContatosRepository.Preparar([], fones);

        Assert.Equal("Selecione o tipo do telefone.", ContatosRepository.Validar([], fones));
    }
}
