using SistemaKaneko.Data;
using SistemaKaneko.Models;
using SistemaKaneko.Tests.Infra;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Integracao;

// Filtro de período das listas (Utils/Periodo): o banco corta o que é antigo, mas o que ainda está em
// aberto (nota/conta PENDENTE, OS não fechada) aparece qualquer que seja a data.
[Collection(ColecaoBanco.Nome)]
public class PeriodoTestes(BancoTeste banco)
{
    private static readonly DateTime Desde90 = Periodo.Desde(90)!.Value;

    [Fact]
    public void Desde_conta_os_dias_para_tras_e_null_e_todo_o_periodo()
    {
        Assert.Equal(DateTime.Today.AddDays(-30), Periodo.Desde(30));
        Assert.Null(Periodo.Desde(null));
        Assert.Contains(Periodo.Opcoes, o => o.Dias == Periodo.Padrao);
    }

    [SkippableFact]
    public async Task Notas_de_entrada_antigas_somem_menos_as_pendentes()
    {
        banco.Exigir();
        var notas = new NotaEntradaRepository(banco.Db, banco.Banco());
        var fornecedor = await Cenario.CriarFornecedorAsync(banco.Db);
        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var produto = await Cenario.CriarProdutoAsync(banco.Db);

        async Task Nota(string numero, int diasAtras, bool confirmar)
        {
            var n = Cenario.NotaEntrada(numero, fornecedor, condicao, produto, 1, 10);
            n.DataEmissao = DateTime.Today.AddDays(-diasAtras);
            await notas.InserirAsync(n);
            if (confirmar)
                await notas.ConfirmarAsync(numero, "55", "1", fornecedor);
        }

        await Nota("1", 200, confirmar: false);   // antiga pendente
        await Nota("2", 200, confirmar: true);    // antiga conferida
        await Nota("3", 10, confirmar: true);     // recente

        string[] Numeros(IEnumerable<NotasEntradas> l) =>
            l.Where(n => n.IdFornecedor == fornecedor).Select(n => n.Numero).Order().ToArray();

        Assert.Equal(["1", "3"], Numeros(await notas.ListarAsync(Desde90)));
        Assert.Equal(["1", "2", "3"], Numeros(await notas.ListarAsync()));

        // A conta da nota antiga (vencida há 170 dias) aparece enquanto pendente e some depois de paga.
        var contas = new ContaPagarRepository(banco.Db, banco.Banco());
        bool TemContaDa(IEnumerable<ContasPagar> l, string numero) =>
            l.Any(c => c.IdFornecedor == fornecedor && c.NotaNumero == numero);

        var lista = await contas.ListarAsync(Desde90);
        Assert.True(TemContaDa(lista, "2"));
        Assert.True(TemContaDa(lista, "3"));

        await contas.PagarAsync("2", "55", "1", fornecedor, 1, DateTime.Today, await Cenario.CriarFormaPagamentoAsync(banco.Db));
        Assert.False(TemContaDa(await contas.ListarAsync(Desde90), "2"));
        Assert.True(TemContaDa(await contas.ListarAsync(), "2"));
    }

    [SkippableFact]
    public async Task Os_antiga_fechada_some_e_aberta_continua()
    {
        banco.Exigir();
        var repo = new OrdemServicoRepository(banco.Db, banco.Banco());

        async Task<int> Os(string situacao, int diasAtras)
        {
            var (cliente, funcionario, aparelho) = await Cenario.CriarDadosOsAsync(banco.Db);
            var os = await repo.InserirAsync(new OrdemServicos
            {
                IdCliente = cliente,
                IdFuncionario = funcionario,
                IdAparelho = aparelho,
                IdSituacaoOS = await Cenario.CriarSituacaoOsAsync(banco.Db, situacao),
                TipoOs = "BALCAO",
                Ativo = true,
                DataAtendimento = DateOnly.FromDateTime(DateTime.Today.AddDays(-diasAtras))
            });
            return os.NumeroOs;
        }

        var antigaAberta = await Os("ANDAMENTO", 200);
        var antigaFechada = await Os("ENTREGUE", 200);
        var recenteFechada = await Os("FECHADA", 5);

        var lista = (await repo.ListarAsync(Desde90)).Select(o => o.NumeroOs).ToHashSet();
        Assert.Contains(antigaAberta, lista);
        Assert.DoesNotContain(antigaFechada, lista);
        Assert.Contains(recenteFechada, lista);

        Assert.Contains(antigaFechada, (await repo.ListarAsync()).Select(o => o.NumeroOs));
    }
}
