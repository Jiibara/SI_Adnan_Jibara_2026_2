using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Seguranca;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Cadastro de usuários, login e as travas de segurança do próprio usuário.
[Collection(ColecaoBanco.Nome)]
public class UsuariosTestes(BancoTeste banco)
{
    private const string Senha = "senha-de-teste";

    private UsuariosRepository Usuarios(int? logado = null) => new(banco.Db, banco.Banco(logado));

    // Permissão de pesquisar e editar Usuários (o mínimo para gerenciar usuários).
    private async Task<List<PermissoesUsuario>> PermissaoDeGerenciarUsuariosAsync()
    {
        var modulos = await new PermissoesRepository(banco.Db).ListarModulosAsync();
        var usuarios = modulos.Single(m => m.Modulo == ModulosSistema.Usuarios);
        return [new PermissoesUsuario { IdModulo = usuarios.IdModulo, PodePesquisar = true, PodeEditar = true }];
    }

    private async Task<Usuarios> CriarAsync(List<PermissoesUsuario> permissoes, string? login = null)
    {
        var sufixo = Cenario.Sufixo().ToLowerInvariant();
        var u = new Usuarios
        {
            Usuario = login ?? $"Teste.{sufixo}",
            Email = $"teste.{sufixo}@exemplo.com",
            Ativo = true
        };
        return await Usuarios().InserirAsync(u, Senha, permissoes);
    }

    [SkippableFact]
    public async Task Login_e_email_sao_gravados_em_minusculas_e_o_login_ignora_maiusculas()
    {
        banco.Exigir();
        var u = await CriarAsync(await PermissaoDeGerenciarUsuariosAsync());

        Assert.Equal(u.Usuario.ToLowerInvariant(), u.Usuario);

        var autenticado = await Usuarios().AutenticarAsync(u.Usuario.ToUpperInvariant(), Senha);
        Assert.NotNull(autenticado);
        Assert.Equal(u.IdUsuario, autenticado!.IdUsuario);

        Assert.Null(await Usuarios().AutenticarAsync(u.Usuario, "senha-errada"));
    }

    [SkippableFact]
    public async Task Usuario_inativo_nao_entra()
    {
        banco.Exigir();
        var u = await CriarAsync(await PermissaoDeGerenciarUsuariosAsync());
        u.Ativo = false;
        await Usuarios().AtualizarAsync(u, null, await PermissaoDeGerenciarUsuariosAsync());

        Assert.Null(await Usuarios().AutenticarAsync(u.Usuario, Senha));
    }

    [SkippableFact]
    public async Task Senha_curta_e_recusada()
    {
        banco.Exigir();
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Usuarios().InserirAsync(new Usuarios { Usuario = "x" + Cenario.Sufixo(), Email = "x@x.com", Ativo = true }, "123", []));

        Assert.Equal($"A senha deve ter ao menos {UsuariosRepository.SenhaMinimo} caracteres.", erro.Message);
    }

    [SkippableFact]
    public async Task Usuario_nao_pode_se_desativar()
    {
        banco.Exigir();
        var permissoes = await PermissaoDeGerenciarUsuariosAsync();
        var u = await CriarAsync(permissoes);
        u.Ativo = false;

        // Logado como o próprio usuário.
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Usuarios(logado: u.IdUsuario).AtualizarAsync(u, null, permissoes));

        Assert.Equal("Você não pode desativar o seu próprio usuário.", erro.Message);
    }

    [SkippableFact]
    public async Task Usuario_nao_pode_tirar_de_si_o_acesso_a_usuarios()
    {
        banco.Exigir();
        var u = await CriarAsync(await PermissaoDeGerenciarUsuariosAsync());

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Usuarios(logado: u.IdUsuario).AtualizarAsync(u, null, []));

        Assert.Equal("Você não pode remover do seu próprio usuário a permissão de alterar usuários.", erro.Message);
    }

    [SkippableFact]
    public async Task Trocar_a_propria_senha_confere_a_senha_atual()
    {
        banco.Exigir();
        var u = await CriarAsync(await PermissaoDeGerenciarUsuariosAsync());
        var repo = Usuarios(logado: u.IdUsuario);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.AlterarSenhaAsync(u.IdUsuario, "senha-errada", "nova-senha-123"));
        Assert.Equal("A senha atual não confere.", erro.Message);

        await repo.AlterarSenhaAsync(u.IdUsuario, Senha, "nova-senha-123");
        Assert.NotNull(await Usuarios().AutenticarAsync(u.Usuario, "nova-senha-123"));
        Assert.Null(await Usuarios().AutenticarAsync(u.Usuario, Senha));
    }
}
