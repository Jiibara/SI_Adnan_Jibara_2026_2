using SistemaKaneko.Data;
using SistemaKaneko.Tests.Infra;

namespace SistemaKaneko.Tests.Integracao;

// As listagens carregam os registros relacionados (cidade, condição, parcelas) em lote, numa consulta só
// para todas as linhas: cada linha tem que continuar recebendo o seu, e o ObterAsync de um registro também.
[Collection(ColecaoBanco.Nome)]
public class ListagensTestes(BancoTeste banco)
{
    [SkippableFact]
    public async Task Clientes_vem_com_a_propria_cidade_e_condicao()
    {
        banco.Exigir();

        var condicao = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 30));
        var cliente1 = await Cenario.CriarClienteAsync(banco.Db);
        var cliente2 = await Cenario.CriarClienteAsync(banco.Db);

        await using (var cmd = banco.Db.CreateCommand(
            "UPDATE clientes SET id_condicao_pagamento = @c WHERE id_cliente = @id"))
        {
            cmd.Parameters.AddWithValue("@c", condicao);
            cmd.Parameters.AddWithValue("@id", cliente1);
            await cmd.ExecuteNonQueryAsync();
        }

        var repo = new ClientesRepository(banco.Db, banco.Banco());
        var lista = (await repo.ListarAsync()).ToList();
        var c1 = lista.Single(c => c.IdCliente == cliente1);
        var c2 = lista.Single(c => c.IdCliente == cliente2);

        Assert.Equal(c1.IdCidade, c1.Cidade?.IdCidade);
        Assert.Equal(c2.IdCidade, c2.Cidade?.IdCidade);
        Assert.NotEqual(c1.IdCidade, c2.IdCidade);
        Assert.Equal(condicao, c1.Condicao?.IdCondicaoPagamento);
        Assert.Null(c2.Condicao);

        var obtido = await repo.ObterAsync(cliente1);
        Assert.Equal(c1.IdCidade, obtido?.Cidade?.IdCidade);
        // A tela mostra "Cidade - UF" com o que vem na lista, sem carregar todas as cidades e estados.
        Assert.Equal("TS", c1.Cidade?.Estado?.Uf);
        Assert.Equal("TS", obtido?.Cidade?.Estado?.Uf);
        Assert.Equal(condicao, obtido?.Condicao?.IdCondicaoPagamento);
    }

    [SkippableFact]
    public async Task Condicoes_vem_com_as_proprias_parcelas_em_ordem()
    {
        banco.Exigir();

        var tres = await Cenario.CriarCondicaoAsync(banco.Db, (30m, 30), (30m, 60), (40m, 90));
        var uma = await Cenario.CriarCondicaoAsync(banco.Db, (100m, 0));

        var repo = new CondicoesPagamentoRepository(banco.Db, banco.Banco());
        var lista = (await repo.ListarAsync()).ToList();

        var parcelasTres = lista.Single(c => c.IdCondicaoPagamento == tres).Parcelas!;
        Assert.Equal([1, 2, 3], parcelasTres.Select(p => p.NumeroParcela));
        Assert.Equal([30, 60, 90], parcelasTres.Select(p => p.Dias));
        Assert.All(parcelasTres, p => Assert.Equal(tres, p.IdCondicaoPagamento));

        Assert.Single(lista.Single(c => c.IdCondicaoPagamento == uma).Parcelas!);
        Assert.Equal(3, (await repo.ObterAsync(tres))?.Parcelas?.Count);
    }
}
