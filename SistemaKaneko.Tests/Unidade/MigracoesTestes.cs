using SistemaKaneko.Data;

namespace SistemaKaneko.Tests.Unidade;

// Os scripts de Migracoes/ vão embutidos no sistema e o DbUp os aplica em ordem de nome.
public class MigracoesTestes
{
    [Fact]
    public void Scripts_estao_embutidos_e_numerados_em_sequencia()
    {
        var scripts = Migracoes.Scripts();

        Assert.NotEmpty(scripts);
        Assert.Equal("0001_estrutura-inicial.sql", scripts[0].Nome);
        // Sem buraco nem número repetido: 1, 2, 3...
        Assert.Equal(Enumerable.Range(1, scripts.Count), scripts.Select(s => s.Numero));
    }

    [Fact]
    public void Estrutura_inicial_cria_as_tabelas_e_da_acesso_ao_adminkerp()
    {
        var inicial = Migracoes.Scripts()[0].Sql;

        Assert.Contains("CREATE TABLE usuarios", inicial);
        Assert.Contains("GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO adminkerp", inicial);
    }

    [Fact]
    public void Script_que_cria_tabela_ou_sequencia_da_acesso_ao_adminkerp()
    {
        // Objetos novos são do postgres: sem GRANT o sistema (adminkerp) recebe "permissão negada".
        foreach (var script in Migracoes.Scripts())
        {
            var cria = script.Sql.Contains("CREATE TABLE", StringComparison.OrdinalIgnoreCase)
                || script.Sql.Contains("CREATE SEQUENCE", StringComparison.OrdinalIgnoreCase);
            if (cria)
                Assert.True(script.Sql.Contains("adminkerp"), $"{script.Nome} cria tabela/sequência sem GRANT para adminkerp.");
        }
    }
}
