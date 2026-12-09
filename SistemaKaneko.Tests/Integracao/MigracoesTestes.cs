using Npgsql;
using SistemaKaneko.Data;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// O banco de testes tem de estar com todas as migrações (o BancoTeste já recusa se não estiver).
//
// Os testes do próprio comando "migrar" precisam criar bancos, o que só o postgres pode: rodam só com a
// variável KERP_TESTE_POSTGRES (conexão do postgres, ex.: "Host=127.0.0.1;Username=postgres;Password=...")
// e usam um banco descartável kerp_teste_migracao, apagado no fim.
[Collection(ColecaoBanco.Nome)]
public class MigracoesTestes(BancoTeste banco)
{
    private const string VariavelPostgres = "KERP_TESTE_POSTGRES";
    private const string BancoDescartavel = "kerp_teste_migracao";

    [SkippableFact]
    public async Task Banco_de_testes_nao_tem_migracao_pendente()
    {
        banco.Exigir();

        Assert.Empty(await Migracoes.PendentesAsync(banco.Db));
    }

    [SkippableFact]
    public async Task Banco_vazio_recebe_todas_e_rodar_de_novo_nao_muda_nada()
    {
        var conexao = await CriarBancoDescartavelAsync();
        try
        {
            var primeira = await Migracoes.ExecutarAsync(conexao);
            Assert.True(primeira.Sucesso, primeira.Erro);
            Assert.False(primeira.BancoExistenteMarcado);
            Assert.Equal(Migracoes.Scripts().Select(s => s.Nome), primeira.Aplicados);

            var segunda = await Migracoes.ExecutarAsync(conexao);
            Assert.True(segunda.Sucesso, segunda.Erro);
            Assert.Empty(segunda.Aplicados);
        }
        finally
        {
            await ApagarBancoDescartavelAsync();
        }
    }

    [SkippableFact]
    public async Task Banco_existente_completo_so_marca_a_estrutura_inicial()
    {
        var conexao = await CriarBancoDescartavelAsync();
        try
        {
            // Como um banco criado pelo antigo criar-banco.sql: estrutura completa, sem controle de migrações.
            await ExecutarSqlAsync(conexao, Migracoes.Scripts()[0].Sql);

            var r = await Migracoes.ExecutarAsync(conexao);

            Assert.True(r.Sucesso, r.Erro);
            Assert.True(r.BancoExistenteMarcado);
            Assert.DoesNotContain("0001_estrutura-inicial.sql", r.Aplicados);
            Assert.Equal(Migracoes.Scripts().Skip(1).Select(s => s.Nome), r.Aplicados);
        }
        finally
        {
            await ApagarBancoDescartavelAsync();
        }
    }

    [SkippableFact]
    public async Task Banco_existente_incompleto_e_recusado_sem_alterar_nada()
    {
        var conexao = await CriarBancoDescartavelAsync();
        try
        {
            await ExecutarSqlAsync(conexao, Migracoes.Scripts()[0].Sql + "\nDROP TABLE recuperacao_senha;");

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Migracoes.ExecutarAsync(conexao));

            Assert.Contains("scripts/recuperacao-senha.sql", ex.Message);
            await using var con = new NpgsqlConnection(conexao);
            await con.OpenAsync();
            await using var cmd = new NpgsqlCommand($"SELECT to_regclass('public.{Migracoes.TabelaControle}') IS NULL", con);
            Assert.True((bool)(await cmd.ExecuteScalarAsync())!);
        }
        finally
        {
            await ApagarBancoDescartavelAsync();
        }
    }

    private static string ConexaoPostgres()
    {
        var conexao = Environment.GetEnvironmentVariable(VariavelPostgres);
        Skip.If(string.IsNullOrWhiteSpace(conexao),
            $"Defina {VariavelPostgres} (conexão do postgres) para testar o comando migrar num banco descartável.");
        return conexao!;
    }

    private static async Task<string> CriarBancoDescartavelAsync()
    {
        var admin = new NpgsqlConnectionStringBuilder(ConexaoPostgres()) { Database = "postgres", Pooling = false };
        await ExecutarSqlAsync(admin.ConnectionString, $"DROP DATABASE IF EXISTS {BancoDescartavel} WITH (FORCE)");
        await ExecutarSqlAsync(admin.ConnectionString, $"CREATE DATABASE {BancoDescartavel} TEMPLATE template0 ENCODING 'UTF8'");
        return new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = BancoDescartavel }.ConnectionString;
    }

    private static async Task ApagarBancoDescartavelAsync()
    {
        var admin = new NpgsqlConnectionStringBuilder(ConexaoPostgres()) { Database = "postgres", Pooling = false };
        await ExecutarSqlAsync(admin.ConnectionString, $"DROP DATABASE IF EXISTS {BancoDescartavel} WITH (FORCE)");
    }

    private static async Task ExecutarSqlAsync(string conexao, string sql)
    {
        await using var con = new NpgsqlConnection(conexao);
        await con.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, con);
        await cmd.ExecuteNonQueryAsync();
    }
}
