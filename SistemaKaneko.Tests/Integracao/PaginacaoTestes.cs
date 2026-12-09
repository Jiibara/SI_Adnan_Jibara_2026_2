using Npgsql;
using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Integracao;

// Listas paginadas no servidor (Data/ListagemPaginada): pesquisa, filtros, período, total, soma e páginas
// são resolvidos no banco. Cada teste pesquisa pelo nome do fornecedor/cliente que ele mesmo criou.
[Collection(ColecaoBanco.Nome)]
public class PaginacaoTestes(BancoTeste banco)
{
    private async Task<string> NomeAsync(string sql, int id)
    {
        await using var cmd = banco.Db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@id", id);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    [SkippableFact]
    public async Task Notas_de_entrada_e_contas_paginam_pesquisam_e_somam_no_banco()
    {
        banco.Exigir();
        var notas = new NotaEntradaRepository(banco.Db, banco.Banco());
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var nome = await NomeAsync("SELECT fornecedor FROM fornecedores WHERE id_fornecedor = @id", fornecedor);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        foreach (var (numero, dias) in new[] { ("1", 3), ("2", 2), ("3", 1) })
        {
            var n = Cenario.NotaEntrada(numero, fornecedor, condicao, produto, 1, 10);
            n.DataEmissao = DateTime.Today.AddDays(-dias);
            await notas.InserirAsync(n);
        }

        var consulta = new ConsultaPaginada { Texto = nome.ToLowerInvariant(), TamanhoPagina = 2 };

        var pagina1 = await notas.ListarPaginaAsync(consulta);
        Assert.Equal((3, 2, 1), (pagina1.Total, pagina1.TotalPaginas, pagina1.Pagina));
        Assert.Equal(["3", "2"], pagina1.Itens.Select(n => n.Numero));   // mais recentes primeiro

        consulta.Pagina = 9;                                                // além do fim: fica na última
        var ultima = await notas.ListarPaginaAsync(consulta);
        Assert.Equal((2, 2), (ultima.Pagina, consulta.Pagina));
        Assert.Equal(["1"], ultima.Itens.Select(n => n.Numero));

        Assert.Equal(0, (await notas.ListarPaginaAsync(new ConsultaPaginada { Texto = nome + " X" })).Total);

        // Contas das notas confirmadas: o "em aberto" soma todas as pendentes do filtro, não só a página.
        await notas.ConfirmarAsync("1", "55", "1", fornecedor);
        await notas.ConfirmarAsync("2", "55", "1", fornecedor);
        var contas = new ContaPagarRepository(banco.Db, banco.Banco());
        var consultaContas = new ConsultaPaginada { Texto = nome, TamanhoPagina = 1 };

        var abertas = await contas.ListarPaginaAsync(consultaContas);
        Assert.Equal((2, 20m), (abertas.Total, abertas.Soma));
        Assert.Single(abertas.Itens);

        await contas.PagarAsync("1", "55", "1", fornecedor, 1, DateTime.Today, await Cenario.CriarFormaPagamentoAsync(banco.Db));
        var depois = await contas.ListarPaginaAsync(consultaContas);
        Assert.Equal((2, 10m), (depois.Total, depois.Soma));

        consultaContas.Texto = $"{nome} PAGA";
        Assert.Equal(0, (await contas.ListarPaginaAsync(consultaContas)).Total);   // pesquisa é um texto só
    }

    [SkippableFact]
    public async Task Notas_de_saida_separam_o_tipo_e_contas_a_receber_pesquisam_pelo_cliente()
    {
        banco.Exigir();
        var notas = new NotaSaidaRepository(banco.Db, banco.Banco());
        var cliente = await Cenario.CriarClienteAsync(banco.Db);
        var nome = await NomeAsync("SELECT cliente FROM clientes WHERE id_cliente = @id", cliente);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        await notas.InserirAsync(Cenario.NotaSaida(cliente, condicao, produto, 1, 25));

        var consulta = new ConsultaPaginada { Texto = nome };
        Assert.Equal(1, (await notas.ListarPaginaAsync(TiposNotaSaida.Produto, consulta)).Total);
        Assert.Equal(0, (await notas.ListarPaginaAsync(TiposNotaSaida.Servico, consulta)).Total);

        var contas = new ContasReceberRepository(banco.Db, banco.Banco());
        Assert.Equal(0, (await contas.ListarPaginaAsync(consulta)).Total);
    }

    [SkippableFact]
    public async Task Contas_avulsas_filtram_por_fornecedor_situacao_e_vencimento()
    {
        banco.Exigir();
        var repo = new ContaPagarAvulsaRepository(banco.Db, banco.Banco());
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var nome = await NomeAsync("SELECT fornecedor FROM fornecedores WHERE id_fornecedor = @id", fornecedor);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (50m, 0), (50m, 30));
        var forma = await Cenario.CriarFormaPagamentoAsync(banco.Db);

        ContasPagarAvulsa Parcela(int numero, int dias) => new()
        {
            NotaNumero = "PG1", NotaModelo = "99", NotaSerie = "1", IdFornecedor = fornecedor,
            IdCondicaoPagamento = condicao, IdFormaPagamento = forma, NumeroParcela = numero, TotalParcelas = 2,
            ValorOriginal = 50m, DataEmissao = DateTime.Today, DataVencimento = DateTime.Today.AddDays(dias)
        };

        await repo.InserirVariasAsync([Parcela(1, 0), Parcela(2, 30)]);
        await repo.PagarAsync("PG1", "99", "1", fornecedor, 1, DateTime.Today, forma);

        var todas = await repo.ListarPaginaAsync(new ConsultaPaginada(), idFornecedor: fornecedor);
        Assert.Equal((2, 50m), (todas.Total, todas.Soma));

        Assert.Equal([1], (await repo.ListarPaginaAsync(new ConsultaPaginada(), fornecedor, "PAGA")).Itens.Select(c => c.NumeroParcela));
        Assert.Equal([2], (await repo.ListarPaginaAsync(new ConsultaPaginada(), fornecedor, "PENDENTE")).Itens.Select(c => c.NumeroParcela));
        Assert.Equal([2], (await repo.ListarPaginaAsync(new ConsultaPaginada(), fornecedor,
            vencimentoInicial: DateTime.Today.AddDays(1))).Itens.Select(c => c.NumeroParcela));

        Assert.Equal(2, (await repo.ListarPaginaAsync(new ConsultaPaginada { Texto = nome })).Total);
    }

    [SkippableFact]
    public async Task Ordens_de_servico_pesquisam_pelo_cliente()
    {
        banco.Exigir();
        var repo = new OrdemServicoRepository(banco.Db, banco.Banco());
        var (cliente, funcionario, aparelho) = await Cenario.CriarDadosOsAsync(banco.Db);
        var nome = await NomeAsync("SELECT cliente FROM clientes WHERE id_cliente = @id", cliente);

        var os = await repo.InserirAsync(new OrdemServicos
        {
            IdCliente = cliente,
            IdFuncionario = funcionario,
            IdAparelho = aparelho,
            IdSituacaoOS = await Cenario.CriarSituacaoOsAsync(banco.Db, "ABERTA"),
            TipoOs = "BALCAO",
            Ativo = true,
            DataAtendimento = DateOnly.FromDateTime(DateTime.Today)
        });

        var pagina = await repo.ListarPaginaAsync(new ConsultaPaginada { Texto = nome });
        Assert.Equal([os.NumeroOs], pagina.Itens.Select(o => o.NumeroOs));
        Assert.Equal(1, (await repo.ListarPaginaAsync(new ConsultaPaginada { Texto = os.NumeroOs.ToString() })).Itens.Count(o => o.NumeroOs == os.NumeroOs));
    }
}
