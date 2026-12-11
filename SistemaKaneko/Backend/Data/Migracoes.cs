using System.Text;
using System.Text.RegularExpressions;
using DbUp;
using DbUp.Engine;
using Npgsql;

namespace SistemaKaneko.Data;

// Migrações do banco (DbUp): os scripts de Migracoes/ (0001_..., 0002_...) vão embutidos no sistema e
// são aplicados em ordem pelo comando "migrar". A tabela schemaversions guarda os já aplicados, então
// rodar de novo só aplica o que falta. Cada script roda na sua transação: se um falha, ele é desfeito,
// não é anotado e os seguintes não rodam.
//
// Criar tabela, índice ou trigger exige o dono dos objetos (postgres), e o sistema conecta como
// adminkerp, que só lê e grava dados. Por isso o sistema não migra sozinho ao iniciar: só avisa no log
// (VerificarPendentesAsync), e o comando roda à parte com a conexão do postgres:
//
//   $env:KERP_MIGRACAO_CONEXAO = "Host=...;Database=kerp;Username=postgres;Password=..."
//   dotnet SistemaKaneko.dll migrar        (ou: dotnet run -- migrar)
//
// Uma migração aplicada não é editada: correção vai numa migração nova. Tabela ou sequência nova
// precisa de GRANT para adminkerp no próprio script.
public static partial class Migracoes
{
    public const string Comando = "migrar";
    public const string VariavelConexao = "KERP_MIGRACAO_CONEXAO";
    public const string TabelaControle = "schemaversions";

    private const string PrefixoRecurso = "Migracoes/";
    private const string Inicial = "0001_estrutura-inicial.sql";

    public sealed record Script(int Numero, string Nome, string Sql);

    public sealed record Resultado(bool Sucesso, bool BancoExistenteMarcado, IReadOnlyList<string> Aplicados, string? Erro);

    [GeneratedRegex(@"^(\d{4})_[a-z0-9-]+\.sql$")]
    private static partial Regex NomeValido();

    // Scripts embutidos (csproj: EmbeddedResource com LogicalName "Migracoes/<arquivo>"), em ordem.
    public static IReadOnlyList<Script> Scripts()
    {
        var assembly = typeof(Migracoes).Assembly;
        var lista = new List<Script>();
        foreach (var recurso in assembly.GetManifestResourceNames().Where(r => r.StartsWith(PrefixoRecurso)))
        {
            var nome = recurso[PrefixoRecurso.Length..];
            var m = NomeValido().Match(nome);
            if (!m.Success)
                throw new InvalidOperationException($"Nome de migração inválido: {nome} (use 0000_nome-do-script.sql).");

            using var stream = assembly.GetManifestResourceStream(recurso)!;
            using var leitor = new StreamReader(stream, Encoding.UTF8);
            lista.Add(new Script(int.Parse(m.Groups[1].Value), nome, leitor.ReadToEnd()));
        }
        return lista.OrderBy(s => s.Numero).ToList();
    }

    // Comando "migrar": devolve o código de saída do processo (0 = ok).
    public static async Task<int> ExecutarComandoAsync(string[] argumentos, TextWriter saida)
    {
        var conexao = Environment.GetEnvironmentVariable(VariavelConexao);
        var i = Array.IndexOf(argumentos, "--conexao");
        if (i >= 0 && i + 1 < argumentos.Length)
            conexao = argumentos[i + 1];

        if (string.IsNullOrWhiteSpace(conexao))
        {
            saida.WriteLine($"""
                Informe a conexão do usuário dono do banco (postgres) na variável {VariavelConexao}
                ou com --conexao "Host=...;Database=...;Username=postgres;Password=...".
                """);
            return 2;
        }

        Console.OutputEncoding = Encoding.UTF8;
        var banco = new NpgsqlConnectionStringBuilder(conexao).Database;
        saida.WriteLine($"Migrando o banco '{banco}'...");

        Resultado r;
        try
        {
            r = await ExecutarAsync(conexao, mostrarNoConsole: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NpgsqlException)
        {
            saida.WriteLine($"Migração interrompida: {ex.Message}");
            return 1;
        }

        if (r.BancoExistenteMarcado)
            saida.WriteLine($"Banco já existente: {Inicial} foi marcada como aplicada, sem rodar.");
        if (!r.Sucesso)
        {
            saida.WriteLine($"Migração interrompida: {r.Erro}");
            return 1;
        }
        saida.WriteLine(r.Aplicados.Count == 0
            ? "Nenhuma migração pendente."
            : $"Aplicadas: {string.Join(", ", r.Aplicados)}.");
        return 0;
    }

    public static async Task<Resultado> ExecutarAsync(string conexao, bool mostrarNoConsole = false)
    {
        var scripts = Scripts();
        var marcado = false;

        // Banco criado antes das migrações (pelo antigo criar-banco.sql + scripts de atualização):
        // tem as tabelas mas não tem o controle. Se estiver completo, só anota a 0001 como aplicada.
        await using (var con = new NpgsqlConnection(conexao))
        {
            await con.OpenAsync();
            await using (var cmd = new NpgsqlCommand("SELECT has_schema_privilege(current_user, 'public', 'CREATE')", con))
            {
                if (!(bool)(await cmd.ExecuteScalarAsync())!)
                    throw new InvalidOperationException(
                        $"o usuário '{con.UserName}' não pode alterar a estrutura do banco. Use a conexão do postgres (dono dos objetos).");
            }

            if (!await ExisteAsync(con, TabelaControle) && await ExisteAsync(con, "usuarios"))
            {
                var faltando = await FaltandoNoBancoExistenteAsync(con);
                if (faltando.Count > 0)
                    throw new InvalidOperationException(
                        "o banco já tem tabelas, mas não está igual à estrutura inicial. Rode antes os scripts de atualização " +
                        "de scripts/ que faltam (como postgres) e tente de novo. Falta: " + string.Join("; ", faltando) + ".");

                var marcacao = Motor(conexao, scripts.Where(s => s.Nome == Inicial), mostrarNoConsole).MarkAsExecuted();
                if (!marcacao.Successful)
                    return new Resultado(false, false, [], marcacao.Error?.Message ?? "erro desconhecido");
                marcado = true;
            }
        }

        var resultado = Motor(conexao, scripts, mostrarNoConsole).PerformUpgrade();
        var aplicados = resultado.Scripts.Select(s => s.Name).ToList();
        if (!resultado.Successful)
            return new Resultado(false, marcado, aplicados, resultado.Error?.Message ?? "erro desconhecido");

        // O sistema (adminkerp) lê o controle para avisar de migrações pendentes.
        await using (var con = new NpgsqlConnection(conexao))
        {
            await con.OpenAsync();
            await using var cmd = new NpgsqlCommand($"""
                DO $$
                BEGIN
                    IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'adminkerp') THEN
                        GRANT SELECT ON {TabelaControle} TO adminkerp;
                    END IF;
                END $$;
                """, con);
            await cmd.ExecuteNonQueryAsync();
        }

        return new Resultado(true, marcado, aplicados, null);
    }

    // Nomes das migrações embutidas que ainda não constam no banco. Roda como adminkerp (só lê).
    // Banco sem a tabela de controle: devolve todas.
    public static async Task<IReadOnlyList<string>> PendentesAsync(NpgsqlDataSource db)
    {
        var aplicadas = new HashSet<string>();
        await using var con = await db.OpenConnectionAsync();
        if (await ExisteAsync(con, TabelaControle))
        {
            await using var cmd = new NpgsqlCommand($"SELECT scriptname FROM {TabelaControle}", con);
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
                aplicadas.Add(rd.GetString(0));
        }
        return Scripts().Select(s => s.Nome).Where(n => !aplicadas.Contains(n)).ToList();
    }

    // Chamado ao iniciar o sistema: só registra no log.
    public static async Task VerificarPendentesAsync(NpgsqlDataSource db, ILogger logger)
    {
        try
        {
            var pendentes = await PendentesAsync(db);
            if (pendentes.Count > 0)
                logger.LogWarning(
                    "Há {Quantidade} migração(ões) do banco pendente(s): {Scripts}. Rode o comando \"{Comando}\" com a conexão do postgres.",
                    pendentes.Count, string.Join(", ", pendentes), Comando);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Não foi possível verificar as migrações do banco.");
        }
    }

    private static UpgradeEngine Motor(string conexao, IEnumerable<Script> scripts, bool mostrarNoConsole)
    {
        var construtor = DeployChanges.To
            .PostgresqlDatabase(conexao)
            .WithScripts(scripts.Select(s => new SqlScript(s.Nome, s.Sql)))
            .JournalToPostgresqlTable("public", TabelaControle)
            .WithTransactionPerScript()
            // Sem substituição de $variavel$: o SQL usa $$ e $function$ do PostgreSQL.
            .WithVariablesDisabled();
        return (mostrarNoConsole ? construtor.LogToConsole() : construtor.LogToNowhere()).Build();
    }

    private static async Task<bool> ExisteAsync(NpgsqlConnection con, string tabela)
    {
        await using var cmd = new NpgsqlCommand("SELECT to_regclass(@nome) IS NOT NULL", con);
        cmd.Parameters.AddWithValue("@nome", "public." + tabela);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    // Um objeto de cada script de atualização de scripts/ incorporado à 0001: se falta algum, o banco
    // existente não está na estrutura inicial e anotar a 0001 como aplicada esconderia a diferença.
    private static readonly (string Script, string Consulta)[] Conferencias =
    [
        ("historico-permissoes.sql", "SELECT to_regclass('public.historico_permissoes') IS NOT NULL"),
        ("recuperacao-senha.sql", "SELECT to_regclass('public.recuperacao_senha') IS NOT NULL"),
        ("defeitos-procedimentos.sql", "SELECT to_regclass('public.defeitos_procedimentos') IS NOT NULL"),
        ("contatos.sql", "SELECT to_regclass('public.clientes_telefones') IS NOT NULL"),
        ("os-notas.sql", "SELECT to_regclass('public.servicos_nf_saida') IS NOT NULL AND to_regclass('public.ux_notas_saida_os_tipo') IS NOT NULL"),
        ("indices-unicos.sql", "SELECT to_regclass('public.ux_clientes_cpf_cnpj') IS NOT NULL"),
        ("obrigatorios-not-null.sql", """
            SELECT EXISTS (SELECT FROM information_schema.columns
                            WHERE table_schema = 'public' AND table_name = 'funcionarios'
                              AND column_name = 'id_funcao_funcionario' AND is_nullable = 'NO')
            """),
    ];

    private static async Task<List<string>> FaltandoNoBancoExistenteAsync(NpgsqlConnection con)
    {
        var faltando = new List<string>();
        foreach (var (script, consulta) in Conferencias)
        {
            await using var cmd = new NpgsqlCommand(consulta, con);
            if (!(bool)(await cmd.ExecuteScalarAsync())!)
                faltando.Add("scripts/" + script);
        }
        return faltando;
    }
}
