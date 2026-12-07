using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Vários e-mails e telefones (scripts/contatos.sql): gravados junto com o cadastro, o principal vai para
// as colunas fone/email, alterar substitui a lista e null não mexe nela.
[Collection(ColecaoBanco.Nome)]
public class ContatosTestes(BancoTeste banco)
{
    private ContatosRepository Contatos() => new(banco.Db);
    private FornecedoresRepository Fornecedores() => new(banco.Db, banco.Banco());

    private async Task ExigirTabelasAsync()
    {
        banco.Exigir();
        Skip.IfNot(await Contatos().InstaladoAsync(),
            "scripts/contatos.sql não foi aplicado no kerp_teste (recrie com banco-teste.ps1).");
    }

    private async Task<Fornecedores> NovoFornecedorAsync(List<EmailContato>? emails, List<TelefoneContato>? telefones)
    {
        var f = new Fornecedores
        {
            Fornecedor = "FORNECEDOR CONTATOS " + Cenario.Sufixo(),
            IdCidade = await Cenario.CriarCidadeAsync(banco.Db),
            Ativo = true,
            Emails = emails,
            Telefones = telefones
        };
        return await Fornecedores().InserirAsync(f);
    }

    [SkippableFact]
    public async Task Inserir_grava_os_contatos_e_o_principal_nas_colunas()
    {
        await ExigirTabelasAsync();

        var f = await NovoFornecedorAsync(
            [new() { Email = "Vendas@Fornecedor.com", Tipo = "VENDAS", Contato = "carlos" },
             new() { Email = "financeiro@fornecedor.com", Tipo = "FINANCEIRO", Principal = true }],
            [new() { Fone = "(45) 3222-1111" }, new() { Fone = "(45) 99999-1234", Tipo = "WHATSAPP" }]);

        var salvo = (await Fornecedores().ObterAsync(f.IdFornecedor))!;
        Assert.Equal("financeiro@fornecedor.com", salvo.Email);
        Assert.Equal("4532221111", salvo.Fone);

        var (emails, telefones) = (await Contatos().ListarAsync(CadastroContato.Fornecedores, f.IdFornecedor))!.Value;
        Assert.Equal(["financeiro@fornecedor.com", "vendas@fornecedor.com"], emails.Select(e => e.Email));
        Assert.Equal("CARLOS", emails[1].Contato);
        Assert.Equal(["4532221111", "45999991234"], telefones.Select(t => t.Fone));
        Assert.Equal("WHATSAPP", telefones[1].Tipo);
    }

    [SkippableFact]
    public async Task Atualizar_substitui_a_lista_e_null_nao_mexe()
    {
        await ExigirTabelasAsync();
        var f = await NovoFornecedorAsync([new() { Email = "a@x.com" }], [new() { Fone = "4532221111" }]);

        f.Emails = [new() { Email = "b@x.com" }, new() { Email = "c@x.com", Principal = true }];
        f.Telefones = [];
        await Fornecedores().AtualizarAsync(f);

        var salvo = (await Fornecedores().ObterAsync(f.IdFornecedor))!;
        Assert.Equal("c@x.com", salvo.Email);
        Assert.Null(salvo.Fone);

        // Sem as listas (null): os contatos ficam como estão.
        salvo.Fornecedor += " ALTERADO";
        await Fornecedores().AtualizarAsync(salvo);

        var (emails, telefones) = (await Contatos().ListarAsync(CadastroContato.Fornecedores, f.IdFornecedor))!.Value;
        Assert.Equal(["c@x.com", "b@x.com"], emails.Select(e => e.Email));
        Assert.Empty(telefones);
    }

    [SkippableFact]
    public async Task Contato_invalido_nao_grava_nada()
    {
        await ExigirTabelasAsync();

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            NovoFornecedorAsync([new() { Email = "a@x.com" }, new() { Email = "A@X.com" }], []));

        Assert.Equal("O e-mail a@x.com foi informado mais de uma vez.", erro.Message);
    }

    [SkippableFact]
    public async Task Excluir_o_cadastro_exclui_os_contatos()
    {
        await ExigirTabelasAsync();
        var f = await NovoFornecedorAsync([new() { Email = "a@x.com" }], [new() { Fone = "4532221111" }]);

        await Fornecedores().ExcluirAsync(f.IdFornecedor);

        var (emails, telefones) = (await Contatos().ListarAsync(CadastroContato.Fornecedores, f.IdFornecedor))!.Value;
        Assert.Empty(emails);
        Assert.Empty(telefones);
    }
}
