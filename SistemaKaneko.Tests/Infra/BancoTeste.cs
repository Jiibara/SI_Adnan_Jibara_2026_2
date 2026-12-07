using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Npgsql;
using SistemaKaneko.Data;

namespace SistemaKaneko.Tests.Infra;

// Acesso ao banco de testes (kerp_teste), compartilhado pelos testes de integração.
//
// Conexão: variável de ambiente KERP_TESTE_CONEXAO ou, se ausente, o kerp_teste do PostgreSQL local.
// Crie/recrie o banco com scripts\banco-teste.ps1. Se o banco não estiver disponível, os testes de
// integração são PULADOS (não falham) com a explicação; os testes de unidade rodam sempre.
//
// Por segurança, só aceita bancos com "teste" no nome: os testes gravam dados.
public sealed class BancoTeste : IAsyncLifetime
{
    public const string VariavelAmbiente = "KERP_TESTE_CONEXAO";
    public const string ConexaoPadrao = "Host=127.0.0.1;Port=5432;Database=kerp_teste;Username=adminkerp;Password=kerp";

    private NpgsqlDataSource? db;

    public NpgsqlDataSource Db => db ?? throw new InvalidOperationException(MotivoIndisponivel);

    // Por que o banco não pode ser usado (null = disponível).
    public string? MotivoIndisponivel { get; private set; }

    // Id do usuário 'admin' do banco de testes, usado como autor das gravações.
    public int IdAdmin { get; private set; }

    public async Task InitializeAsync()
    {
        var conexao = Environment.GetEnvironmentVariable(VariavelAmbiente) ?? ConexaoPadrao;
        var nomeBanco = new NpgsqlConnectionStringBuilder(conexao).Database ?? "";

        if (!nomeBanco.Contains("teste", StringComparison.OrdinalIgnoreCase))
        {
            MotivoIndisponivel = $"Por segurança os testes só rodam em banco com 'teste' no nome (configurado: '{nomeBanco}').";
            return;
        }

        try
        {
            db = NpgsqlDataSource.Create(conexao);

            // O banco é criado vazio (scripts/criar-banco.sql): na primeira vez cria o 'admin' dos testes,
            // com uma senha aleatória (nenhum teste faz login com ele).
            await using (var cmd = db.CreateCommand("""
                INSERT INTO usuarios (usuario, email, senha, ativo)
                SELECT 'admin', 'admin@teste.local', @senha, TRUE
                 WHERE NOT EXISTS (SELECT 1 FROM usuarios WHERE lower(usuario) = 'admin')
                """))
            {
                cmd.Parameters.AddWithValue("@senha", BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()));
                await cmd.ExecuteNonQueryAsync();
            }

            await using (var cmd = db.CreateCommand("SELECT id_usuario FROM usuarios WHERE lower(usuario) = 'admin'"))
                IdAdmin = Convert.ToInt32(await cmd.ExecuteScalarAsync()
                    ?? throw new InvalidOperationException("usuário admin não encontrado"));

            // Confere que o banco tem o schema atual (scripts\criar-banco.sql, aplicado pelo banco-teste.ps1).
            await using (var cmd = db.CreateCommand("""
                SELECT count(*) FROM information_schema.columns
                 WHERE table_name = 'notas_saida' AND column_name = 'tipo_nota'
                """))
            {
                if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0)
                    throw new InvalidOperationException("o banco não tem o schema atual de scripts/criar-banco.sql");
            }

            // Mesma sincronização que o sistema faz ao iniciar.
            await PermissoesRepository.SincronizarModulosAsync(db);

            // Como scripts/permissoes-admin.sql: o admin tem tudo. Garante que sempre "sobra um administrador",
            // então os testes de usuários não dependem da ordem em que rodam.
            await using (var cmd = db.CreateCommand("""
                INSERT INTO permissoes_usuarios
                       (id_usuario, id_modulo, pode_pesquisar, pode_incluir, pode_editar, pode_deletar, pode_cancelar)
                SELECT @admin, id_modulo, TRUE, TRUE, TRUE, TRUE, TRUE FROM modulos
                ON CONFLICT (id_usuario, id_modulo) DO NOTHING
                """))
            {
                cmd.Parameters.AddWithValue("@admin", IdAdmin);
                await cmd.ExecuteNonQueryAsync();
            }
        }
        catch (Exception ex)
        {
            MotivoIndisponivel =
                $"Banco de testes indisponível ({ex.Message}). Crie-o com: powershell -ExecutionPolicy Bypass -File scripts\\banco-teste.ps1";
        }
    }

    public async Task DisposeAsync()
    {
        if (db is not null) await db.DisposeAsync();
    }

    // Pula o teste (com a explicação) quando o banco de testes não está disponível.
    public void Exigir() => Skip.If(MotivoIndisponivel is not null, MotivoIndisponivel);

    // O mesmo Banco do sistema, "logado" como o usuário informado (padrão: admin).
    public Banco Banco(int? idUsuario = null) => new(Db, new UsuarioFixo(idUsuario ?? IdAdmin));

    // Sem ninguém logado (telas anônimas, como a recuperação de senha).
    public Banco BancoAnonimo() => new(Db, new Anonimo());

    private sealed class Anonimo : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
    }

    // Simula o usuário logado (claim NameIdentifier), como o cookie faz no sistema.
    private sealed class UsuarioFixo(int idUsuario) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identidade = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, idUsuario.ToString())], "teste");
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identidade)));
        }
    }
}

// Os testes de integração rodam em sequência, compartilhando o mesmo BancoTeste.
[CollectionDefinition(Nome)]
public sealed class ColecaoBanco : ICollectionFixture<BancoTeste>
{
    public const string Nome = "Banco de testes";
}
