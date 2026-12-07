using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Procedimentos sugeridos por defeito (scripts/defeitos-procedimentos.sql): ao abrir a OS, os procedimentos
// ativos dos defeitos reclamados entram sozinhos no checklist, sem repetir e sem checagem.
[Collection(ColecaoBanco.Nome)]
public class DefeitosProcedimentosTestes(BancoTeste banco)
{
    private DefeitosRepository Defeitos() => new(banco.Db, banco.Banco());

    private async Task ExigirTabelaAsync()
    {
        banco.Exigir();
        Skip.IfNot(await Defeitos().ProcedimentosInstaladoAsync(),
            "scripts/defeitos-procedimentos.sql não foi aplicado no kerp_teste (recrie com banco-teste.ps1).");
    }

    private async Task<int> CriarProcedimentoAsync(bool ativo = true)
    {
        var p = await new ProcedimentosRepository(banco.Db, banco.Banco())
            .InserirAsync(new Procedimentos { Procedimento = "PROC " + Cenario.Sufixo(), Ativo = ativo });
        return p.IdProcedimento;
    }

    private async Task<int> CriarDefeitoAsync(params int[] idsProcedimentos)
    {
        await using var cmd = banco.Db.CreateCommand(
            "INSERT INTO tipos_defeitos (tipo_defeito, ativo) VALUES (@nome, TRUE) RETURNING id_tipo_defeito");
        cmd.Parameters.AddWithValue("@nome", "TIPO " + Cenario.Sufixo());
        var idTipo = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        var d = await Defeitos().InserirAsync(
            new Defeitos { Defeito = "DEFEITO " + Cenario.Sufixo(), IdTipoDefeito = idTipo, Ativo = true },
            idsProcedimentos);
        return d.IdDefeito;
    }

    private async Task<OrdemServicos> AbrirOsAsync(params int[] idsDefeito)
    {
        var cliente = await Cenario.CriarClienteAsync(banco.Db);
        var idCidade = await Cenario.CriarCidadeAsync(banco.Db);

        await using var cmd = banco.Db.CreateCommand("""
            WITH funcao AS (
                INSERT INTO funcoes_funcionarios (funcao_funcionario, salario_base, ativo)
                VALUES ('FUNCAO ' || @sufixo, 0, TRUE) RETURNING id_funcao_funcionario
            ), funcionario AS (
                INSERT INTO funcionarios (funcionario, apelido, data_admissao, salario, id_cidade, id_funcao_funcionario, ativo)
                SELECT 'FUNC ' || @sufixo, 'FUNC ' || @sufixo, CURRENT_DATE, 0, @cidade, id_funcao_funcionario, TRUE FROM funcao
                RETURNING id_funcionario
            ), aparelho AS (
                INSERT INTO aparelhos (aparelho, ativo) VALUES ('AP ' || @sufixo, TRUE) RETURNING id_aparelho
            ), situacao AS (
                INSERT INTO situacoes_os (situacao_os, ativo) VALUES ('ABERTA ' || @sufixo, TRUE) RETURNING id_situacao_os
            )
            SELECT funcionario.id_funcionario, aparelho.id_aparelho, situacao.id_situacao_os
              FROM funcionario, aparelho, situacao
            """);
        cmd.Parameters.AddWithValue("@sufixo", Cenario.Sufixo());
        cmd.Parameters.AddWithValue("@cidade", idCidade);

        int funcionario, aparelho, situacao;
        await using (var rd = await cmd.ExecuteReaderAsync())
        {
            await rd.ReadAsync();
            (funcionario, aparelho, situacao) = (rd.GetInt32(0), rd.GetInt32(1), rd.GetInt32(2));
        }

        var os = new OrdemServicos
        {
            IdCliente = cliente,
            IdFuncionario = funcionario,
            IdAparelho = aparelho,
            IdSituacaoOS = situacao,
            TipoOs = "BALCAO",
            Ativo = true,
            DataAtendimento = DateOnly.FromDateTime(DateTime.Today),
            DefeitoOs = idsDefeito.Select(id => new DefeitosOS { IdDefeito = id }).ToList()
        };

        var repo = new OrdemServicoRepository(banco.Db, banco.Banco());
        await repo.InserirAsync(os);
        return (await repo.ObterAsync(os.NumeroOs))!;
    }

    [SkippableFact]
    public async Task Abrir_os_inclui_procedimentos_ativos_dos_defeitos_sem_repetir()
    {
        await ExigirTabelaAsync();
        var comum = await CriarProcedimentoAsync();
        var soDoPrimeiro = await CriarProcedimentoAsync();
        var inativo = await CriarProcedimentoAsync(ativo: false);

        var defeito1 = await CriarDefeitoAsync(comum, soDoPrimeiro, inativo);
        var defeito2 = await CriarDefeitoAsync(comum);

        var os = await AbrirOsAsync(defeito1, defeito2);

        Assert.Equal(
            new[] { comum, soDoPrimeiro }.Order(),
            os.ProcedimentosOs.Select(p => p.IdProcedimento).Order());
        Assert.All(os.ProcedimentosOs, p => Assert.False(p.Checagem));

        var previstos = await Defeitos().ListarProcedimentosSugeridosAsync([defeito1, defeito2]);
        Assert.Equal(os.ProcedimentosOs.Count, previstos.Count);
    }

    [SkippableFact]
    public async Task Alterar_defeito_substitui_os_procedimentos_e_null_nao_mexe()
    {
        await ExigirTabelaAsync();
        var a = await CriarProcedimentoAsync();
        var b = await CriarProcedimentoAsync();
        var id = await CriarDefeitoAsync(a);
        var repo = Defeitos();
        var defeito = (await repo.ObterAsync(id))!;

        await repo.AtualizarAsync(defeito, [b]);
        Assert.Equal([b], (await repo.ListarProcedimentosAsync(id))!.Select(p => p.IdProcedimento));

        await repo.AtualizarAsync(defeito);
        Assert.Equal([b], (await repo.ListarProcedimentosAsync(id))!.Select(p => p.IdProcedimento));

        await repo.AtualizarAsync(defeito, []);
        Assert.Empty((await repo.ListarProcedimentosAsync(id))!);
    }

    [SkippableFact]
    public async Task Os_sem_procedimentos_ligados_abre_com_checklist_vazio()
    {
        await ExigirTabelaAsync();
        var defeito = await CriarDefeitoAsync();

        var os = await AbrirOsAsync(defeito);

        Assert.Empty(os.ProcedimentosOs);
    }
}
