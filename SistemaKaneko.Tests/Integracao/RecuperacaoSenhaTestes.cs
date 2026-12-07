using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Seguranca;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Precisa do scripts/recuperacao-senha.sql no kerp_teste (o banco-teste.ps1 aplica).
[Collection(ColecaoBanco.Nome)]
public class RecuperacaoSenhaTestes(BancoTeste banco)
{
    private const string SenhaAntiga = "senha-antiga";
    private const string SenhaNova = "senha-nova-123";
    private const int Validade = 30;
    private const int MaximoPorHora = 3;

    private RecuperacaoSenhaRepository Recuperacao() => new(banco.Db, banco.BancoAnonimo());
    private UsuariosRepository Usuarios() => new(banco.Db, banco.Banco());

    private async Task ExigirAsync()
    {
        banco.Exigir();
        await using var cmd = banco.Db.CreateCommand("SELECT to_regclass('public.recuperacao_senha') IS NOT NULL");
        Skip.If(await cmd.ExecuteScalarAsync() is not true,
            "Tabela recuperacao_senha ausente no kerp_teste: recrie o banco com scripts\\banco-teste.ps1.");
    }

    private async Task<Usuarios> CriarUsuarioAsync(bool ativo = true)
    {
        var sufixo = Cenario.Sufixo().ToLowerInvariant();
        var u = await Usuarios().InserirAsync(new Usuarios
        {
            Usuario = $"rec.{sufixo}",
            Email = $"rec.{sufixo}@exemplo.com",
            Ativo = true
        }, SenhaAntiga, []);

        if (!ativo)
        {
            u.Ativo = false;
            await Usuarios().AtualizarAsync(u, null, []);
        }
        return u;
    }

    private async Task<string> SolicitarAsync(Usuarios u)
    {
        var pedidos = await Recuperacao().SolicitarAsync(u.Email, "127.0.0.1", Validade, MaximoPorHora);
        return Assert.Single(pedidos).Token;
    }

    private async Task ExpirarAsync(string token)
    {
        await using var cmd = banco.Db.CreateCommand(
            "UPDATE recuperacao_senha SET expira_em = LOCALTIMESTAMP - interval '1 minute' WHERE token_hash = @hash");
        cmd.Parameters.AddWithValue("@hash", TokenRecuperacao.Hash(token));
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    [SkippableFact]
    public async Task Pedido_por_email_cria_token_valido_e_grava_so_o_hash()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();

        var primeiro = await SolicitarAsync(u);
        var maiusculas = Assert.Single(await Recuperacao().SolicitarAsync(u.Email.ToUpperInvariant(), null, Validade, MaximoPorHora));

        Assert.Equal(u.IdUsuario, maiusculas.IdUsuario);
        Assert.Equal(u.Email, maiusculas.Email);
        Assert.NotEqual(primeiro, maiusculas.Token);
        Assert.Equal(SituacaoToken.Valido, await Recuperacao().ValidarAsync(primeiro));

        await using var cmd = banco.Db.CreateCommand("""
            SELECT token_hash, expira_em - data_criacao, id_usuario_ultima_alteracao, ip_solicitante
              FROM recuperacao_senha WHERE id_usuario = @id ORDER BY id_recuperacao LIMIT 1
            """);
        cmd.Parameters.AddWithValue("@id", u.IdUsuario);
        await using var rd = await cmd.ExecuteReaderAsync();
        Assert.True(await rd.ReadAsync());
        Assert.Equal(TokenRecuperacao.Hash(primeiro), rd.GetString(0));
        var validade = rd.GetTimeSpan(1);
        Assert.InRange(validade, TimeSpan.FromMinutes(Validade - 1), TimeSpan.FromMinutes(Validade));
        Assert.Equal(u.IdUsuario, rd.GetInt32(2));   // auditoria em nome do próprio usuário
        Assert.Equal("127.0.0.1", rd.GetString(3));
    }

    [SkippableFact]
    public async Task Login_usuario_inexistente_ou_inativo_nao_gera_token()
    {
        await ExigirAsync();
        var ativo = await CriarUsuarioAsync();
        var inativo = await CriarUsuarioAsync(ativo: false);

        Assert.Empty(await Recuperacao().SolicitarAsync(ativo.Usuario, null, Validade, MaximoPorHora));   // login não vale
        Assert.Empty(await Recuperacao().SolicitarAsync("nao.existe." + Cenario.Sufixo() + "@exemplo.com", null, Validade, MaximoPorHora));
        Assert.Empty(await Recuperacao().SolicitarAsync(inativo.Email, null, Validade, MaximoPorHora));
        Assert.Empty(await Recuperacao().SolicitarAsync("   ", null, Validade, MaximoPorHora));
    }

    [SkippableFact]
    public async Task Limite_de_pedidos_por_usuario_na_ultima_hora()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();

        for (var i = 0; i < MaximoPorHora; i++)
            await SolicitarAsync(u);

        Assert.Empty(await Recuperacao().SolicitarAsync(u.Email, null, Validade, MaximoPorHora));
    }

    [SkippableFact]
    public async Task Token_valido_troca_a_senha_marca_como_usado_e_invalida_os_outros()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();
        var outro = await SolicitarAsync(u);
        var token = await SolicitarAsync(u);

        await Recuperacao().RedefinirAsync(token, SenhaNova);

        Assert.NotNull(await Usuarios().AutenticarAsync(u.Usuario, SenhaNova));
        Assert.Null(await Usuarios().AutenticarAsync(u.Usuario, SenhaAntiga));
        Assert.Equal(SituacaoToken.Usado, await Recuperacao().ValidarAsync(token));
        Assert.Equal(SituacaoToken.Usado, await Recuperacao().ValidarAsync(outro));

        // Auditoria: a alteração é do próprio usuário (não havia ninguém logado).
        var alterado = await Usuarios().ObterAsync(u.IdUsuario);
        Assert.Equal(u.IdUsuario, alterado!.IdUsuarioUltimaAlteracao);

        var historico = await new PermissoesRepository(banco.Db).ListarHistoricoAsync(u.IdUsuario);
        if (historico is not null)
        {
            var senha = historico.First();
            Assert.Equal("SENHA", senha.Acao);
            Assert.Equal("Senha redefinida pelo próprio usuário (recuperação por e-mail)", senha.Alteracoes);
            Assert.Equal(u.IdUsuario, senha.IdUsuarioUltimaAlteracao);
        }
    }

    [SkippableFact]
    public async Task Token_usado_nao_pode_ser_usado_de_novo()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();
        var token = await SolicitarAsync(u);
        await Recuperacao().RedefinirAsync(token, SenhaNova);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Recuperacao().RedefinirAsync(token, "outra-senha-999"));

        Assert.Equal(TokenRecuperacao.Mensagem(SituacaoToken.Usado), erro.Message);
        Assert.NotNull(await Usuarios().AutenticarAsync(u.Usuario, SenhaNova));
    }

    [SkippableFact]
    public async Task Token_expirado_e_recusado_e_a_senha_nao_muda()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();
        var token = await SolicitarAsync(u);
        await ExpirarAsync(token);

        Assert.Equal(SituacaoToken.Expirado, await Recuperacao().ValidarAsync(token));
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Recuperacao().RedefinirAsync(token, SenhaNova));

        Assert.Equal(TokenRecuperacao.Mensagem(SituacaoToken.Expirado), erro.Message);
        Assert.NotNull(await Usuarios().AutenticarAsync(u.Usuario, SenhaAntiga));
    }

    [SkippableFact]
    public async Task Token_inexistente_ou_de_usuario_desativado_e_invalido()
    {
        await ExigirAsync();
        Assert.Equal(SituacaoToken.Invalido, await Recuperacao().ValidarAsync(TokenRecuperacao.Gerar().Token));
        Assert.Equal(SituacaoToken.Invalido, await Recuperacao().ValidarAsync("lixo"));
        Assert.Equal(SituacaoToken.Invalido, await Recuperacao().ValidarAsync(null));

        var u = await CriarUsuarioAsync();
        var token = await SolicitarAsync(u);
        u.Ativo = false;
        await Usuarios().AtualizarAsync(u, null, []);

        Assert.Equal(SituacaoToken.Invalido, await Recuperacao().ValidarAsync(token));
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => Recuperacao().RedefinirAsync(token, SenhaNova));
        Assert.Equal(TokenRecuperacao.Mensagem(SituacaoToken.Invalido), erro.Message);
    }

    [SkippableFact]
    public async Task Senha_nova_fora_das_regras_e_recusada_sem_gastar_o_token()
    {
        await ExigirAsync();
        var u = await CriarUsuarioAsync();
        var token = await SolicitarAsync(u);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => Recuperacao().RedefinirAsync(token, "123"));

        Assert.Equal($"A senha deve ter ao menos {UsuariosRepository.SenhaMinimo} caracteres.", erro.Message);
        Assert.Equal(SituacaoToken.Valido, await Recuperacao().ValidarAsync(token));
    }
}
