using Npgsql;
using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// Ordem de serviço (UC101–UC105): abertura com os itens, datas, bloqueio da OS fechada,
// listas de abertas/faturáveis e a ligação com a nota de serviço (uma nota ativa de cada tipo por OS).
[Collection(ColecaoBanco.Nome)]
public class OrdemServicoTestes(BancoTeste banco)
{
    private OrdemServicoRepository Repo() => new(banco.Db, banco.Banco());
    private NotaSaidaRepository Notas() => new(banco.Db, banco.Banco());

    private async Task<OrdemServicos> NovaOsAsync(int idSituacao, params int[] idsServico)
    {
        var (cliente, funcionario, aparelho) = await Cenario.CriarDadosOsAsync(banco.Db);
        return new OrdemServicos
        {
            IdCliente = cliente,
            IdFuncionario = funcionario,
            IdAparelho = aparelho,
            IdSituacaoOS = idSituacao,
            TipoOs = "BALCAO",
            Ativo = true,
            DataAtendimento = DateOnly.FromDateTime(DateTime.Today),
            ServicoOs = idsServico.Select(id => new ServicosOS { IdServico = id, Quantidade = 1, ValorUnitario = 80 }).ToList()
        };
    }

    // Abre a OS na situação informada (o nome define se fica aberta ou fechada) com um serviço de R$ 80,00.
    private async Task<OrdemServicos> AbrirOsAsync(string situacao)
    {
        var idSituacao = await Cenario.CriarSituacaoOsAsync(banco.Db, situacao);
        var os = await NovaOsAsync(idSituacao, await Cenario.CriarServicoAsync(banco.Db, 80));
        return await Repo().InserirAsync(os);
    }

    // Fecha a OS direto no banco (a tela muda a situação pela OS Técnica, que só altera OS aberta).
    private async Task MudarSituacaoAsync(int numeroOs, string situacao)
    {
        var idSituacao = await Cenario.CriarSituacaoOsAsync(banco.Db, situacao);
        await using var cmd = banco.Db.CreateCommand(
            "UPDATE ordem_servicos SET id_situacao_os = @situacao WHERE numero_os = @os");
        cmd.Parameters.AddWithValue("@situacao", idSituacao);
        cmd.Parameters.AddWithValue("@os", numeroOs);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<NotasSaidas> NotaServicoAsync(OrdemServicos os, int? idCliente = null)
    {
        var idCondicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 0));
        var idServico = os.ServicoOs[0].IdServico;
        return new NotasSaidas
        {
            Modelo = "SE",
            Serie = "1",
            IdCliente = idCliente ?? os.IdCliente,
            DataEmissao = DateTime.Today,
            TipoFrete = "CIF",
            TipoNota = TiposNotaSaida.Servico,
            NumeroOs = os.NumeroOs,
            ValorTotal = 80,
            IdCondicaoPagamento = idCondicao,
            Servicos = [new ServicosNotaSaida { IdServico = idServico, Quantidade = 1, ValorUnitario = 80, ValorTotal = 80 }]
        };
    }

    [SkippableFact]
    public async Task Abrir_os_grava_numero_e_itens()
    {
        banco.Exigir();
        var idSituacao = await Cenario.CriarSituacaoOsAsync(banco.Db, "ABERTA");
        var servico1 = await Cenario.CriarServicoAsync(banco.Db);
        var servico2 = await Cenario.CriarServicoAsync(banco.Db);
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        var os = await NovaOsAsync(idSituacao, servico1, servico2);
        os.ProdutoOs = [new ProdutosOS { IdProduto = produto, Quantidade = 2, ValorUnitario = 15, Aprovado = "APROVADO" }];
        os.ModeloAparelho = "MODELO X";
        await Repo().InserirAsync(os);

        Assert.True(os.NumeroOs > 0);
        var lida = (await Repo().ObterAsync(os.NumeroOs))!;
        Assert.Equal(os.IdCliente, lida.IdCliente);
        Assert.Equal("MODELO X", lida.ModeloAparelho);
        Assert.Equal(new[] { servico1, servico2 }.Order(), lida.ServicoOs.Select(s => s.IdServico).Order());
        var item = Assert.Single(lida.ProdutoOs);
        Assert.Equal((produto, 2, 15m, "APROVADO"), (item.IdProduto, item.Quantidade, item.ValorUnitario, item.Aprovado));
    }

    [SkippableFact]
    public async Task Datas_fora_de_ordem_sao_recusadas_e_nada_e_gravado()
    {
        banco.Exigir();
        var idSituacao = await Cenario.CriarSituacaoOsAsync(banco.Db, "ABERTA");
        var hoje = DateOnly.FromDateTime(DateTime.Today);

        var inicioAntes = await NovaOsAsync(idSituacao);
        inicioAntes.DataInicioServico = hoje.AddDays(-1);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Repo().InserirAsync(inicioAntes));
        Assert.Equal("A data de início do serviço não pode ser anterior à data de atendimento.", ex.Message);

        var fimAntes = await NovaOsAsync(idSituacao);
        fimAntes.DataInicioServico = hoje;
        fimAntes.DataHoraFim = DateTime.Today.AddDays(-1);
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Repo().InserirAsync(fimAntes));
        Assert.Equal("A data de término não pode ser anterior à data de início do serviço.", ex.Message);

        Assert.Empty(await Repo().ListarPorClienteAsync(inicioAntes.IdCliente));
        Assert.Empty(await Repo().ListarPorClienteAsync(fimAntes.IdCliente));
    }

    [SkippableFact]
    public async Task Alterar_os_aberta_troca_os_itens()
    {
        banco.Exigir();
        var os = await AbrirOsAsync("ANDAMENTO");
        var outroServico = await Cenario.CriarServicoAsync(banco.Db);

        os.ServicoOs = [new ServicosOS { IdServico = outroServico, Quantidade = 3, ValorUnitario = 10 }];
        os.Observacao = "TROCOU";
        await Repo().AtualizarAsync(os);

        var lida = (await Repo().ObterAsync(os.NumeroOs))!;
        var servico = Assert.Single(lida.ServicoOs);
        Assert.Equal((outroServico, 3, 10m), (servico.IdServico, servico.Quantidade, servico.ValorUnitario));
        Assert.Equal("TROCOU", lida.Observacao);
    }

    [SkippableTheory]
    [InlineData("FECHADA")]
    [InlineData("ENTREGUE")]
    [InlineData("CANCELADA")]
    public async Task Os_fechada_ou_cancelada_nao_pode_ser_alterada(string situacao)
    {
        banco.Exigir();
        var os = await AbrirOsAsync("ABERTA");
        await MudarSituacaoAsync(os.NumeroOs, situacao);

        os.Observacao = "NAO DEVE GRAVAR";
        os.ServicoOs = [];
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Repo().AtualizarAsync(os));
        Assert.Equal("OS fechada: não pode ser alterada.", ex.Message);

        var lida = (await Repo().ObterAsync(os.NumeroOs))!;
        Assert.Equal("", lida.Observacao);
        Assert.Single(lida.ServicoOs);
    }

    [SkippableFact]
    public async Task Alterar_os_inexistente_avisa()
    {
        banco.Exigir();
        var os = await NovaOsAsync(await Cenario.CriarSituacaoOsAsync(banco.Db, "ABERTA"));
        os.NumeroOs = int.MaxValue;

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repo().AtualizarAsync(os));
        Assert.Equal("Ordem de serviço não encontrada.", ex.Message);
    }

    [SkippableFact]
    public async Task Lista_de_abertas_traz_so_as_que_nao_fecharam()
    {
        banco.Exigir();
        var aberta = await AbrirOsAsync("ANDAMENTO");
        var fechada = await AbrirOsAsync("FECHADA");
        var cancelada = await AbrirOsAsync("CANCELADA");

        var abertas = (await Repo().ListarAbertasAsync()).Select(o => o.NumeroOs).ToHashSet();

        Assert.Contains(aberta.NumeroOs, abertas);
        Assert.DoesNotContain(fechada.NumeroOs, abertas);
        Assert.DoesNotContain(cancelada.NumeroOs, abertas);
    }

    [SkippableFact]
    public async Task Faturaveis_sao_as_fechadas_nao_canceladas_com_itens_do_tipo()
    {
        banco.Exigir();
        var aberta = await AbrirOsAsync("ABERTA");
        var cancelada = await AbrirOsAsync("CANCELADA");
        var fechada = await AbrirOsAsync("FECHADA");

        // Produto não aprovado não entra na nota de saída.
        var produto = await Cenario.CriarProdutoAsync(banco.Db);
        var comProduto = await NovaOsAsync(await Cenario.CriarSituacaoOsAsync(banco.Db, "CONCLUIDA"));
        comProduto.ProdutoOs =
        [
            new ProdutosOS { IdProduto = produto, Quantidade = 1, ValorUnitario = 50, Aprovado = "APROVADO" },
            new ProdutosOS { IdProduto = await Cenario.CriarProdutoAsync(banco.Db), Quantidade = 1, ValorUnitario = 99, Aprovado = "RECUSADO" }
        ];
        await Repo().InserirAsync(comProduto);

        var servico = (await Repo().ListarFaturaveisAsync(TiposNotaSaida.Servico)).ToDictionary(o => o.NumeroOs);
        var produtos = (await Repo().ListarFaturaveisAsync(TiposNotaSaida.Produto)).ToDictionary(o => o.NumeroOs);

        Assert.False(servico.ContainsKey(aberta.NumeroOs));
        Assert.False(servico.ContainsKey(cancelada.NumeroOs));
        Assert.Equal(80m, servico[fechada.NumeroOs].Valor);
        Assert.False(produtos.ContainsKey(fechada.NumeroOs));      // não tem produto
        Assert.False(servico.ContainsKey(comProduto.NumeroOs));    // não tem serviço
        Assert.Equal(50m, produtos[comProduto.NumeroOs].Valor);    // só o aprovado
    }

    [SkippableFact]
    public async Task Nota_de_servico_da_os_uma_ativa_por_vez()
    {
        banco.Exigir();
        var os = await AbrirOsAsync("FECHADA");

        var primeira = await Notas().InserirAsync(await NotaServicoAsync(os));
        Assert.DoesNotContain(await Repo().ListarFaturaveisAsync(TiposNotaSaida.Servico), o => o.NumeroOs == os.NumeroOs);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Notas().InserirAsync(await NotaServicoAsync(os)));
        Assert.Equal($"A OS {os.NumeroOs} já tem a nota de serviço {primeira.Numero}/1.", ex.Message);

        // Cancelada a nota, a OS volta a ser faturável e aceita outra.
        await Notas().CancelarAsync(primeira.Numero, primeira.Modelo, primeira.Serie, primeira.IdCliente, "TESTE");
        Assert.Contains(await Repo().ListarFaturaveisAsync(TiposNotaSaida.Servico), o => o.NumeroOs == os.NumeroOs);

        var segunda = await Notas().InserirAsync(await NotaServicoAsync(os));
        Assert.NotEqual(primeira.Numero, segunda.Numero);
    }

    [SkippableFact]
    public async Task Nota_de_servico_recusa_os_aberta_cancelada_ou_de_outro_cliente()
    {
        banco.Exigir();
        var aberta = await AbrirOsAsync("ABERTA");
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Notas().InserirAsync(await NotaServicoAsync(aberta)));
        Assert.StartsWith($"A OS {aberta.NumeroOs} está com situação ABERTA ", ex.Message);
        Assert.EndsWith(". Só OS fechada pode gerar nota.", ex.Message);

        var cancelada = await AbrirOsAsync("CANCELADA");
        ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Notas().InserirAsync(await NotaServicoAsync(cancelada)));
        Assert.EndsWith(". Só OS fechada pode gerar nota.", ex.Message);

        var fechada = await AbrirOsAsync("FECHADA");
        var outroCliente = await Cenario.CriarClienteAsync(banco.Db);
        ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Notas().InserirAsync(await NotaServicoAsync(fechada, outroCliente)));
        Assert.Equal($"A nota precisa ser do mesmo cliente da OS {fechada.NumeroOs}.", ex.Message);
    }

    [SkippableFact]
    public async Task Excluir_apaga_a_os_e_os_itens_mas_nao_a_que_tem_nota()
    {
        banco.Exigir();
        var semNota = await AbrirOsAsync("ABERTA");
        await Repo().ExcluirAsync(semNota.NumeroOs);
        Assert.Null(await Repo().ObterAsync(semNota.NumeroOs));

        await using (var cmd = banco.Db.CreateCommand("SELECT count(*) FROM servicos_os WHERE numero_os = @os"))
        {
            cmd.Parameters.AddWithValue("@os", semNota.NumeroOs);
            Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync())!);
        }

        var comNota = await AbrirOsAsync("FECHADA");
        await Notas().InserirAsync(await NotaServicoAsync(comNota));

        var ex = await Assert.ThrowsAsync<PostgresException>(() => Repo().ExcluirAsync(comNota.NumeroOs));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);
        var lida = await Repo().ObterAsync(comNota.NumeroOs);
        Assert.NotNull(lida);
        Assert.Single(lida.ServicoOs);   // a transação desfez a exclusão dos itens
    }
}
