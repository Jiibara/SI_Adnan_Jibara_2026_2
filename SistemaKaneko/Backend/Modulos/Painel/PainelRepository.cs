using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

// Consultas do painel da tela inicial. Só leitura: nada aqui grava no banco.
// As regras de OS (em andamento, faturável) ficam no OrdemServicoRepository, que o painel reaproveita.
public class PainelRepository(NpgsqlDataSource db)
{
    // Parcelas em aberto de cada origem, com o saldo ainda não pago/recebido.
    private const string AbertasPagar = """
        SELECT 'PAGAR' AS origem,
               c.nota_numero || ' parc. ' || c.numero_parcela || '/' || c.total_parcelas AS documento,
               coalesce(f.fornecedor, '') AS nome,
               c.data_vencimento,
               greatest(c.valor_original - c.valor_pago, 0) AS valor
          FROM contas_pagar c
          LEFT JOIN fornecedores f ON f.id_fornecedor = c.id_fornecedor
         WHERE upper(c.situacao) NOT IN ('PAGA', 'CANCELADA')
        """;

    private const string AbertasAvulsa = """
        SELECT 'AVULSA' AS origem,
               c.nota_numero || ' parc. ' || c.numero_parcela || '/' || c.total_parcelas AS documento,
               coalesce(f.fornecedor, '') AS nome,
               c.data_vencimento,
               greatest(c.valor_original - c.valor_pago, 0) AS valor
          FROM contas_pagar_avulsa c
          LEFT JOIN fornecedores f ON f.id_fornecedor = c.id_fornecedor
         WHERE upper(c.situacao) NOT IN ('PAGA', 'CANCELADA')
        """;

    private const string AbertasReceber = """
        SELECT 'RECEBER' AS origem,
               c.nota_numero || ' parc. ' || c.numero_parcela || '/' || c.total_parcelas AS documento,
               coalesce(cl.cliente, '') AS nome,
               c.data_vencimento,
               greatest(c.valor_original - c.valor_recebido, 0) AS valor
          FROM contas_receber c
          LEFT JOIN clientes cl ON cl.id_cliente = c.id_cliente
         WHERE upper(c.situacao) NOT IN ('RECEBIDO', 'RECEBIDA', 'CANCELADA')
        """;

    // Resumo (vencidas / a vencer até limite) e a lista das parcelas que vencem até lá,
    // só das origens informadas (as que o usuário pode ver).
    public async Task<(List<PainelResumoContas> Resumo, List<PainelConta> Lista)> ContasAsync(
        IReadOnlyCollection<string> origens, DateOnly hoje, DateOnly limite, int maxLista)
    {
        var partes = new List<string>();
        if (origens.Contains(OrigemContaPainel.Pagar)) partes.Add(AbertasPagar);
        if (origens.Contains(OrigemContaPainel.Avulsa)) partes.Add(AbertasAvulsa);
        if (origens.Contains(OrigemContaPainel.Receber)) partes.Add(AbertasReceber);

        if (partes.Count == 0) return ([], []);

        var abertas = string.Join("\nUNION ALL\n", partes);

        await using var cmd = db.CreateCommand($"""
            WITH abertas AS ({abertas})
            SELECT origem,
                   count(*) FILTER (WHERE data_vencimento < @hoje),
                   coalesce(sum(valor) FILTER (WHERE data_vencimento < @hoje), 0),
                   count(*) FILTER (WHERE data_vencimento BETWEEN @hoje AND @limite),
                   coalesce(sum(valor) FILTER (WHERE data_vencimento BETWEEN @hoje AND @limite), 0)
              FROM abertas
             GROUP BY origem;

            WITH abertas AS ({abertas})
            SELECT origem, documento, nome, data_vencimento, valor
              FROM abertas
             WHERE data_vencimento <= @limite
             ORDER BY data_vencimento, nome
             LIMIT @max;
            """);
        cmd.Parameters.AddWithValue("@hoje", hoje);
        cmd.Parameters.AddWithValue("@limite", limite);
        cmd.Parameters.AddWithValue("@max", maxLista);

        var resumo = new List<PainelResumoContas>();
        var lista = new List<PainelConta>();

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            resumo.Add(new PainelResumoContas(
                rd.GetString(0), (int)rd.GetInt64(1), rd.GetDecimal(2), (int)rd.GetInt64(3), rd.GetDecimal(4)));
        }

        await rd.NextResultAsync();
        while (await rd.ReadAsync())
        {
            lista.Add(new PainelConta(
                rd.GetString(0), rd.GetString(1), rd.GetString(2),
                rd.GetFieldValue<DateOnly>(3), rd.GetDecimal(4)));
        }

        return (resumo, lista);
    }

    // Notas de saída/serviço confirmadas com emissão no período, por tipo.
    public async Task<List<PainelFaturamento>> FaturamentoAsync(DateOnly inicio, DateOnly fim)
    {
        var lista = new List<PainelFaturamento>();

        await using var cmd = db.CreateCommand("""
            SELECT tipo_nota, count(*), coalesce(sum(valor_total), 0)
              FROM notas_saida
             WHERE situacao = 'CONFERIDA'
               AND data_emissao BETWEEN @inicio AND @fim
             GROUP BY tipo_nota
            """);
        cmd.Parameters.AddWithValue("@inicio", inicio);
        cmd.Parameters.AddWithValue("@fim", fim);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
            lista.Add(new PainelFaturamento(rd.GetString(0), (int)rd.GetInt64(1), rd.GetDecimal(2)));

        return lista;
    }

    // Quantidade de notas ainda pendentes (não confirmadas nem canceladas).
    public async Task<PainelNotasPendentes> NotasPendentesAsync()
    {
        await using var cmd = db.CreateCommand("""
            SELECT (SELECT count(*) FROM notas_entrada WHERE situacao = 'PENDENTE'),
                   (SELECT count(*) FROM notas_saida WHERE situacao = 'PENDENTE' AND tipo_nota = 'PRODUTO'),
                   (SELECT count(*) FROM notas_saida WHERE situacao = 'PENDENTE' AND tipo_nota = 'SERVICO')
            """);

        await using var rd = await cmd.ExecuteReaderAsync();
        await rd.ReadAsync();
        return new PainelNotasPendentes((int)rd.GetInt64(0), (int)rd.GetInt64(1), (int)rd.GetInt64(2));
    }
}
