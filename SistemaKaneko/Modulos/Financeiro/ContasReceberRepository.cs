
using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public class ContasReceberRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT cr.*,
               c.id_cliente AS cli_id,
               c.cliente    AS cli_nome,
               c.ativo      AS cli_ativo
          FROM contas_receber cr
          LEFT JOIN clientes c ON c.id_cliente = cr.id_cliente
        """;

    // desde: corta as contas que venceram antes dessa data (Utils/Periodo); PENDENTE aparece sempre. null = todas.
    public async Task<List<ContasReceber>> ListarAsync(DateTime? desde = null)
    {
        var lista = new List<ContasReceber>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE @desde IS NULL OR cr.data_vencimento >= @desde OR cr.situacao = 'PENDENTE'
            ORDER BY cr.data_vencimento,
                     cr.nota_numero,
                     cr.nota_serie,
                     cr.nota_modelo,
                     cr.numero_parcela
            """);
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    // Página da lista (tela de contas a receber): pesquisa em nota, cliente, parcela e situação exibida
    // (VENCIDA = pendente com vencimento passado); período pelo vencimento, com PENDENTE sempre.
    // Soma = valor em aberto (pendentes) de tudo o que atende ao filtro.
    public Task<ResultadoPaginado<ContasReceber>> ListarPaginaAsync(ConsultaPaginada consulta) =>
        ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            """
            (@desde IS NULL OR cr.data_vencimento >= @desde OR cr.situacao = 'PENDENTE')
            AND (@termo IS NULL OR concat_ws(' ', cr.nota_numero, cr.nota_modelo, cr.nota_serie, cr.id_cliente,
                    c.cliente, cr.numero_parcela, cr.total_parcelas,
                    CASE WHEN cr.situacao = 'PENDENTE' AND cr.data_vencimento < CURRENT_DATE THEN 'VENCIDA'
                         ELSE cr.situacao END) ILIKE @termo)
            """,
            "cr.data_vencimento, cr.nota_numero, cr.nota_serie, cr.nota_modelo, cr.numero_parcela",
            consulta,
            Map,
            soma: "sum(valor_total) FILTER (WHERE situacao = 'PENDENTE')");

    public async Task<List<ContasReceber>> ListarPorNotaAsync(string numero, string modelo, string serie, int idCliente)
    {
        var lista = new List<ContasReceber>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE cr.nota_numero = @numero
              AND cr.nota_modelo = @modelo
              AND cr.nota_serie = @serie
              AND cr.id_cliente = @idCliente
            ORDER BY cr.numero_parcela
            """);

        AddKey(cmd, numero, modelo, serie, idCliente);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    public async Task<ContasReceber?> ObterAsync(
        string numero,
        string modelo,
        string serie,
        int idCliente,
        int numeroParcela)
    {
        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE cr.nota_numero = @numero
              AND cr.nota_modelo = @modelo
              AND cr.nota_serie = @serie
              AND cr.id_cliente = @idCliente
              AND cr.numero_parcela = @numeroParcela
            """);

        AddKey(cmd, numero, modelo, serie, idCliente);
        cmd.Parameters.AddWithValue("@numeroParcela", numeroParcela);

        await using var rd = await cmd.ExecuteReaderAsync();

        return await rd.ReadAsync() ? Map(rd) : null;
    }

    public async Task ReceberAsync(
        string numero,
        string modelo,
        string serie,
        int idCliente,
        int numeroParcela,
        DateTime? dataRecebimento,
        int? idFormaPagamento)
    {
        if (!dataRecebimento.HasValue)
            throw new InvalidOperationException("A data do recebimento é obrigatória.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            decimal valorOriginal, percentualJuros, percentualMulta, percentualDesconto;
            DateTime dataVencimento;
            string situacao;

            await using (var cmd = new NpgsqlCommand("""
                SELECT valor_original, situacao, data_vencimento,
                       percentual_juros, percentual_multa, percentual_desconto
                  FROM contas_receber
                 WHERE nota_numero = @numero
                   AND nota_modelo = @modelo
                   AND nota_serie = @serie
                   AND id_cliente = @idCliente
                   AND numero_parcela = @numeroParcela
                 FOR UPDATE
                """, con, tx))
            {
                AddKey(cmd, numero, modelo, serie, idCliente);
                cmd.Parameters.AddWithValue("@numeroParcela", numeroParcela);

                await using var rd = await cmd.ExecuteReaderAsync();

                if (!await rd.ReadAsync())
                    throw new InvalidOperationException("Conta a receber não encontrada.");

                valorOriginal = rd.GetDecimal(rd.GetOrdinal("valor_original"));
                situacao = rd.GetString(rd.GetOrdinal("situacao"));
                dataVencimento = rd.GetDateTime(rd.GetOrdinal("data_vencimento"));
                percentualJuros = rd.IsDBNull(rd.GetOrdinal("percentual_juros")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_juros"));
                percentualMulta = rd.IsDBNull(rd.GetOrdinal("percentual_multa")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_multa"));
                percentualDesconto = rd.IsDBNull(rd.GetOrdinal("percentual_desconto")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_desconto"));
            }

            if (!string.Equals(situacao, "PENDENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A conta a receber não pode ser recebida porque está com situação {situacao}.");

            // Desconto (até o vencimento) ou multa + juros (depois), pelos percentuais da parcela, que vêm da
            // condição de pagamento da nota. Mesma conta que a tela mostra (Utils/EncargosPagamento).
            var (valorDesconto, valorJuros, valorMulta, valorTotal, _) = SistemaKaneko.Utils.EncargosPagamento.Calcular(
                valorOriginal, dataVencimento, dataRecebimento.Value, percentualJuros, percentualMulta, percentualDesconto);

            if (valorTotal <= 0)
                throw new InvalidOperationException("O valor final do recebimento deve ser maior que zero.");

            await using var upd = new NpgsqlCommand("""
                UPDATE contas_receber
                   SET valor_recebido = @valorRecebido,
                       valor_desconto = @valorDesconto,
                       valor_juros = @valorJuros,
                       valor_multa = @valorMulta,
                       valor_total = @valorTotal,
                       data_recebimento = @dataRecebimento,
                       id_forma_pagamento = @idFormaPagamento,
                       situacao = 'RECEBIDO',
                       data_ultima_alteracao = CURRENT_TIMESTAMP
                 WHERE nota_numero = @numero
                   AND nota_modelo = @modelo
                   AND nota_serie = @serie
                   AND id_cliente = @idCliente
                   AND numero_parcela = @numeroParcela
                   AND situacao = 'PENDENTE'
                """, con, tx);

            AddKey(upd, numero, modelo, serie, idCliente);
            upd.Parameters.AddWithValue("@numeroParcela", numeroParcela);
            upd.Parameters.AddWithValue("@valorRecebido", valorTotal);
            upd.Parameters.AddWithValue("@valorDesconto", valorDesconto);
            upd.Parameters.AddWithValue("@valorJuros", valorJuros);
            upd.Parameters.AddWithValue("@valorMulta", valorMulta);
            upd.Parameters.AddWithValue("@valorTotal", valorTotal);
            upd.Parameters.AddWithValue("@dataRecebimento", dataRecebimento.Value.Date);
            upd.Parameters.AddWithValue("@idFormaPagamento", (object?)idFormaPagamento ?? DBNull.Value);

            if (await upd.ExecuteNonQueryAsync() != 1)
                throw new InvalidOperationException("Não foi possível registrar o recebimento.");
        });
    }

    public static async Task GerarContasDaNotaAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        string numero,
        string modelo,
        string serie,
        int idCliente,
        int? idCondicaoPagamento,
        decimal valorTotal,
        DateTime dataEmissao)
    {
        if (!idCondicaoPagamento.HasValue)
            throw new InvalidOperationException("A nota de saída não possui uma condição de pagamento.");

        if (valorTotal <= 0)
            throw new InvalidOperationException("O valor total da nota deve ser maior que zero.");

        await using (var cmdExistente = new NpgsqlCommand("""
            SELECT COUNT(*)
              FROM contas_receber
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_cliente = @idCliente
            """, con, tx))
        {
            AddKey(cmdExistente, numero, modelo, serie, idCliente);

            var existentes = Convert.ToInt32(await cmdExistente.ExecuteScalarAsync());

            if (existentes > 0)
                throw new InvalidOperationException("Já existem contas a receber geradas para esta nota.");
        }

        decimal percentualJuros;
        decimal percentualMulta;
        decimal percentualDesconto;

        await using (var cmdCondicao = new NpgsqlCommand("""
            SELECT percentual_juro,
                   percentual_multa,
                   percentual_desconto
              FROM condicoes_pagamentos
             WHERE id_condicao_pagamento = @idCondicao
            """, con, tx))
        {
            cmdCondicao.Parameters.AddWithValue("@idCondicao", idCondicaoPagamento.Value);

            await using var rd = await cmdCondicao.ExecuteReaderAsync();

            if (!await rd.ReadAsync())
                throw new InvalidOperationException("A condição de pagamento informada não foi encontrada.");

            var iJuros = rd.GetOrdinal("percentual_juro");
            var iMulta = rd.GetOrdinal("percentual_multa");
            var iDesconto = rd.GetOrdinal("percentual_desconto");

            percentualJuros = rd.IsDBNull(iJuros) ? 0 : rd.GetDecimal(iJuros);
            percentualMulta = rd.IsDBNull(iMulta) ? 0 : rd.GetDecimal(iMulta);
            percentualDesconto = rd.IsDBNull(iDesconto) ? 0 : rd.GetDecimal(iDesconto);
        }

        var parcelas = new List<(int NumeroParcela, decimal Percentual, int Dias, int? IdFormaPagamento)>();

        await using (var cmdParcelas = new NpgsqlCommand("""
            SELECT numero_parcela,
                   percentual,
                   dias,
                   id_forma_pagamento
              FROM parcelas
             WHERE id_condicao_pagamento = @idCondicao
             ORDER BY numero_parcela
            """, con, tx))
        {
            cmdParcelas.Parameters.AddWithValue("@idCondicao", idCondicaoPagamento.Value);

            await using var rd = await cmdParcelas.ExecuteReaderAsync();

            var iNumero = rd.GetOrdinal("numero_parcela");
            var iPercentual = rd.GetOrdinal("percentual");
            var iDias = rd.GetOrdinal("dias");
            var iForma = rd.GetOrdinal("id_forma_pagamento");

            while (await rd.ReadAsync())
            {
                parcelas.Add((
                    rd.GetInt32(iNumero),
                    rd.GetDecimal(iPercentual),
                    rd.GetInt32(iDias),
                    rd.IsDBNull(iForma) ? null : rd.GetInt32(iForma)
                ));
            }
        }

        if (parcelas.Count == 0)
            throw new InvalidOperationException("A condição de pagamento não possui parcelas configuradas.");

        var somaPercentuais = parcelas.Sum(x => x.Percentual);

        if (Math.Abs(somaPercentuais - 100m) > 0.01m)
            throw new InvalidOperationException(
                $"Os percentuais das parcelas devem totalizar 100%. Total atual: {somaPercentuais:N2}%.");

        // Mesma regra da prévia da tela: arredonda para baixo e a última parcela fecha o total.
        var valores = SistemaKaneko.Utils.Parcelamento.Dividir(valorTotal, parcelas.Select(p => p.Percentual).ToList());

        for (var i = 0; i < parcelas.Count; i++)
        {
            var parcela = parcelas[i];
            var valorParcela = valores[i];

            var dataVencimento = dataEmissao.Date.AddDays(parcela.Dias);

            await using var cmdInsert = new NpgsqlCommand("""
                INSERT INTO contas_receber
                    (nota_numero, nota_modelo, nota_serie, id_cliente, numero_parcela, total_parcelas,
                     valor_original, valor_recebido, valor_desconto, valor_juros, valor_multa,
                     percentual_juros, percentual_multa, percentual_desconto, valor_total,
                     data_emissao, data_vencimento, data_recebimento, id_forma_pagamento,
                     situacao, observacoes)
                VALUES
                    (@numero, @modelo, @serie, @idCliente, @numeroParcela, @totalParcelas,
                     @valorOriginal, 0.00, 0.00, 0.00, 0.00,
                     @percentualJuros, @percentualMulta, @percentualDesconto, @valorTotal,
                     @dataEmissao, @dataVencimento, NULL, @idFormaPagamento,
                     'PENDENTE', NULL)
                """, con, tx);

            AddKey(cmdInsert, numero, modelo, serie, idCliente);
            cmdInsert.Parameters.AddWithValue("@numeroParcela", parcela.NumeroParcela);
            cmdInsert.Parameters.AddWithValue("@totalParcelas", parcelas.Count);
            cmdInsert.Parameters.AddWithValue("@valorOriginal", valorParcela);
            cmdInsert.Parameters.AddWithValue("@percentualJuros", percentualJuros);
            cmdInsert.Parameters.AddWithValue("@percentualMulta", percentualMulta);
            cmdInsert.Parameters.AddWithValue("@percentualDesconto", percentualDesconto);
            cmdInsert.Parameters.AddWithValue("@valorTotal", valorParcela);
            cmdInsert.Parameters.AddWithValue("@dataEmissao", dataEmissao.Date);
            cmdInsert.Parameters.AddWithValue("@dataVencimento", dataVencimento);
            cmdInsert.Parameters.AddWithValue("@idFormaPagamento", (object?)parcela.IdFormaPagamento ?? DBNull.Value);

            await cmdInsert.ExecuteNonQueryAsync();
        }
    }

    public static async Task CancelarContasDaNotaAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        string numero,
        string modelo,
        string serie,
        int idCliente)
    {
        var situacoes = new List<string>();

        await using (var cmd = new NpgsqlCommand("""
            SELECT situacao
              FROM contas_receber
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_cliente = @idCliente
             FOR UPDATE
            """, con, tx))
        {
            AddKey(cmd, numero, modelo, serie, idCliente);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                situacoes.Add(rd.GetString(0));
        }

        if (situacoes.Any(s =>
                !s.Equals("PENDENTE", StringComparison.OrdinalIgnoreCase) &&
                !s.Equals("CANCELADA", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException(
                "Há contas a receber já baixadas para esta nota. Estorne os recebimentos antes de cancelar.");

        await using var upd = new NpgsqlCommand("""
            UPDATE contas_receber
               SET situacao = 'CANCELADA',
                   data_ultima_alteracao = CURRENT_TIMESTAMP
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_cliente = @idCliente
               AND situacao = 'PENDENTE'
            """, con, tx);

        AddKey(upd, numero, modelo, serie, idCliente);
        await upd.ExecuteNonQueryAsync();
    }

    private static void AddKey(NpgsqlCommand cmd, string numero, string modelo, string serie, int idCliente)
    {
        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@serie", serie);
        cmd.Parameters.AddWithValue("@idCliente", idCliente);
    }

    private static ContasReceber Map(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        var conta = new ContasReceber
        {
            NotaNumero = rd.GetString(O("nota_numero")),
            NotaModelo = rd.GetString(O("nota_modelo")),
            NotaSerie = rd.GetString(O("nota_serie")),
            IdCliente = rd.GetInt32(O("id_cliente")),
            NumeroParcela = rd.GetInt32(O("numero_parcela")),
            TotalParcelas = rd.GetInt32(O("total_parcelas")),
            ValorOriginal = rd.GetDecimal(O("valor_original")),
            ValorRecebido = rd.GetDecimal(O("valor_recebido")),
            ValorDesconto = rd.GetDecimal(O("valor_desconto")),
            ValorJuros = rd.GetDecimal(O("valor_juros")),
            ValorMulta = rd.GetDecimal(O("valor_multa")),
            PercentualJuros = rd.GetDecimal(O("percentual_juros")),
            PercentualMulta = rd.GetDecimal(O("percentual_multa")),
            PercentualDesconto = rd.GetDecimal(O("percentual_desconto")),
            ValorTotal = rd.GetDecimal(O("valor_total")),
            DataEmissao = rd.GetDateTime(O("data_emissao")),
            DataVencimento = rd.GetDateTime(O("data_vencimento")),
            DataRecebimento = rd.IsDBNull(O("data_recebimento")) ? null : rd.GetDateTime(O("data_recebimento")),
            IdFormaPagamento = rd.IsDBNull(O("id_forma_pagamento")) ? null : rd.GetInt32(O("id_forma_pagamento")),
            Situacao = rd.GetString(O("situacao")),
            Observacoes = rd.IsDBNull(O("observacoes")) ? null : rd.GetString(O("observacoes")),
            DataCriacao = rd.GetDateTime(O("data_criacao")),
            DataUltimaAlteracao = rd.GetDateTime(O("data_ultima_alteracao")),
            IdUsuarioUltimaAlteracao = rd.IsDBNull(O("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(O("id_usuario_ultima_alteracao"))
        };

        if (!rd.IsDBNull(O("cli_nome")))
        {
            conta.Cliente = new Clientes
            {
                IdCliente = rd.GetInt32(O("cli_id")),
                Cliente = rd.GetString(O("cli_nome")),
                Ativo = !rd.IsDBNull(O("cli_ativo")) && rd.GetBoolean(O("cli_ativo"))
            };
        }

        return conta;
    }
}
