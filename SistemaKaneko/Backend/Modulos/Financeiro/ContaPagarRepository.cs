using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public class ContaPagarRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT cp.*,
               f.id_fornecedor AS forn_id,
               f.fornecedor    AS forn_nome,
               f.ativo         AS forn_ativo
          FROM contas_pagar cp
          LEFT JOIN fornecedores f ON f.id_fornecedor = cp.id_fornecedor
        """;

    // desde: corta as contas que venceram antes dessa data (Utils/Periodo); PENDENTE aparece sempre. null = todas.
    public async Task<List<ContasPagar>> ListarAsync(DateTime? desde = null)
    {
        var lista = new List<ContasPagar>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE @desde IS NULL OR cp.data_vencimento >= @desde OR cp.situacao = 'PENDENTE'
            ORDER BY cp.data_vencimento,
                     cp.nota_numero,
                     cp.nota_serie,
                     cp.nota_modelo,
                     cp.numero_parcela
            """);
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    // Página da lista (tela de contas a pagar): pesquisa em nota, fornecedor, parcela e situação exibida
    // (VENCIDA = pendente com vencimento passado); período pelo vencimento, com PENDENTE sempre.
    // Soma = valor em aberto (pendentes) de tudo o que atende ao filtro.
    public Task<ResultadoPaginado<ContasPagar>> ListarPaginaAsync(ConsultaPaginada consulta) =>
        ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            """
            (@desde IS NULL OR cp.data_vencimento >= @desde OR cp.situacao = 'PENDENTE')
            AND (@termo IS NULL OR concat_ws(' ', cp.nota_numero, cp.nota_modelo, cp.nota_serie, cp.id_fornecedor,
                    f.fornecedor, cp.numero_parcela, cp.total_parcelas,
                    CASE WHEN cp.situacao = 'PENDENTE' AND cp.data_vencimento < CURRENT_DATE THEN 'VENCIDA'
                         ELSE cp.situacao END) ILIKE @termo)
            """,
            "cp.data_vencimento, cp.nota_numero, cp.nota_serie, cp.nota_modelo, cp.numero_parcela",
            consulta,
            Map,
            soma: "sum(valor_total) FILTER (WHERE situacao = 'PENDENTE')");

    public async Task<List<ContasPagar>> ListarPorNotaAsync(string numero, string modelo, string serie, int idFornecedor)
    {
        var lista = new List<ContasPagar>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE cp.nota_numero = @numero
              AND cp.nota_modelo = @modelo
              AND cp.nota_serie = @serie
              AND cp.id_fornecedor = @idFornecedor
            ORDER BY cp.numero_parcela
            """);

        AddKey(cmd, numero, modelo, serie, idFornecedor);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    public async Task<ContasPagar?> ObterAsync(
        string numero,
        string modelo,
        string serie,
        int idFornecedor,
        int numeroParcela)
    {
        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE cp.nota_numero = @numero
              AND cp.nota_modelo = @modelo
              AND cp.nota_serie = @serie
              AND cp.id_fornecedor = @idFornecedor
              AND cp.numero_parcela = @numeroParcela
            """);

        AddKey(cmd, numero, modelo, serie, idFornecedor);
        cmd.Parameters.AddWithValue("@numeroParcela", numeroParcela);

        await using var rd = await cmd.ExecuteReaderAsync();

        return await rd.ReadAsync() ? Map(rd) : null;
    }

    public async Task PagarAsync(
        string numero,
        string modelo,
        string serie,
        int idFornecedor,
        int numeroParcela,
        DateTime? dataPagamento,
        int? idFormaPagamento)
    {
        if (!dataPagamento.HasValue)
            throw new InvalidOperationException("A data do pagamento é obrigatória.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            decimal valorOriginal, percentualJuros, percentualMulta, percentualDesconto;
            DateTime dataVencimento;
            string situacao;

            await using (var cmd = new NpgsqlCommand("""
                SELECT valor_original, situacao, data_vencimento,
                       percentual_juros, percentual_multa, percentual_desconto
                  FROM contas_pagar
                 WHERE nota_numero = @numero
                   AND nota_modelo = @modelo
                   AND nota_serie = @serie
                   AND id_fornecedor = @idFornecedor
                   AND numero_parcela = @numeroParcela
                 FOR UPDATE
                """, con, tx))
            {
                AddKey(cmd, numero, modelo, serie, idFornecedor);
                cmd.Parameters.AddWithValue("@numeroParcela", numeroParcela);

                await using var rd = await cmd.ExecuteReaderAsync();

                if (!await rd.ReadAsync())
                    throw new InvalidOperationException("Conta a pagar não encontrada.");

                valorOriginal = rd.GetDecimal(rd.GetOrdinal("valor_original"));
                situacao = rd.GetString(rd.GetOrdinal("situacao"));
                dataVencimento = rd.GetDateTime(rd.GetOrdinal("data_vencimento"));
                percentualJuros = rd.IsDBNull(rd.GetOrdinal("percentual_juros")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_juros"));
                percentualMulta = rd.IsDBNull(rd.GetOrdinal("percentual_multa")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_multa"));
                percentualDesconto = rd.IsDBNull(rd.GetOrdinal("percentual_desconto")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_desconto"));
            }

            if (!string.Equals(situacao, "PENDENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A conta a pagar não pode ser paga porque está com situação {situacao}.");

            // Desconto (até o vencimento) ou multa + juros (depois), pelos percentuais da parcela, que vêm da
            // condição de pagamento da nota. Mesma conta que a tela mostra (Utils/EncargosPagamento).
            var (valorDesconto, valorJuros, valorMulta, valorTotal, _) = SistemaKaneko.Utils.EncargosPagamento.Calcular(
                valorOriginal, dataVencimento, dataPagamento.Value, percentualJuros, percentualMulta, percentualDesconto);

            if (valorTotal <= 0)
                throw new InvalidOperationException("O valor final do pagamento deve ser maior que zero.");

            await using var upd = new NpgsqlCommand("""
                UPDATE contas_pagar
                   SET valor_pago = @valorPago,
                       valor_desconto = @valorDesconto,
                       valor_juros = @valorJuros,
                       valor_multa = @valorMulta,
                       valor_total = @valorTotal,
                       data_pagamento = @dataPagamento,
                       id_forma_pagamento = @idFormaPagamento,
                       situacao = 'PAGA',
                       data_ultima_alteracao = CURRENT_TIMESTAMP
                 WHERE nota_numero = @numero
                   AND nota_modelo = @modelo
                   AND nota_serie = @serie
                   AND id_fornecedor = @idFornecedor
                   AND numero_parcela = @numeroParcela
                   AND situacao = 'PENDENTE'
                """, con, tx);

            AddKey(upd, numero, modelo, serie, idFornecedor);
            upd.Parameters.AddWithValue("@numeroParcela", numeroParcela);
            upd.Parameters.AddWithValue("@valorPago", valorTotal);
            upd.Parameters.AddWithValue("@valorDesconto", valorDesconto);
            upd.Parameters.AddWithValue("@valorJuros", valorJuros);
            upd.Parameters.AddWithValue("@valorMulta", valorMulta);
            upd.Parameters.AddWithValue("@valorTotal", valorTotal);
            upd.Parameters.AddWithValue("@dataPagamento", dataPagamento.Value.Date);
            upd.Parameters.AddWithValue("@idFormaPagamento", (object?)idFormaPagamento ?? DBNull.Value);

            if (await upd.ExecuteNonQueryAsync() != 1)
                throw new InvalidOperationException("Não foi possível registrar o pagamento.");
        });
    }

    public static async Task GerarContasDaNotaAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        string numero,
        string modelo,
        string serie,
        int idFornecedor,
        int? idCondicaoPagamento,
        decimal valorTotal,
        DateTime dataEmissao)
    {
        if (!idCondicaoPagamento.HasValue)
            throw new InvalidOperationException("A nota de entrada não possui uma condição de pagamento.");

        if (valorTotal <= 0)
            throw new InvalidOperationException("O valor total da nota deve ser maior que zero.");

        await using (var cmdExistente = new NpgsqlCommand("""
            SELECT COUNT(*)
              FROM contas_pagar
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_fornecedor = @idFornecedor
            """, con, tx))
        {
            AddKey(cmdExistente, numero, modelo, serie, idFornecedor);

            var existentes = Convert.ToInt32(await cmdExistente.ExecuteScalarAsync());

            if (existentes > 0)
                throw new InvalidOperationException("Já existem contas a pagar geradas para esta nota.");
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
                INSERT INTO contas_pagar
                    (nota_numero, nota_modelo, nota_serie, id_fornecedor, numero_parcela, total_parcelas,
                     valor_original, valor_pago, valor_desconto, valor_juros, valor_multa,
                     percentual_juros, percentual_multa, percentual_desconto, valor_total,
                     data_emissao, data_vencimento, data_pagamento, id_forma_pagamento,
                     situacao, observacoes)
                VALUES
                    (@numero, @modelo, @serie, @idFornecedor, @numeroParcela, @totalParcelas,
                     @valorOriginal, 0.00, 0.00, 0.00, 0.00,
                     @percentualJuros, @percentualMulta, @percentualDesconto, @valorTotal,
                     @dataEmissao, @dataVencimento, NULL, @idFormaPagamento,
                     'PENDENTE', NULL)
                """, con, tx);

            AddKey(cmdInsert, numero, modelo, serie, idFornecedor);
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
        int idFornecedor)
    {
        var situacoes = new List<string>();

        await using (var cmd = new NpgsqlCommand("""
            SELECT situacao
              FROM contas_pagar
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_fornecedor = @idFornecedor
             FOR UPDATE
            """, con, tx))
        {
            AddKey(cmd, numero, modelo, serie, idFornecedor);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                situacoes.Add(rd.GetString(0));
        }

        if (situacoes.Any(s =>
                !s.Equals("PENDENTE", StringComparison.OrdinalIgnoreCase) &&
                !s.Equals("CANCELADA", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException(
                "Há contas a pagar já baixadas para esta nota. Estorne os pagamentos antes de cancelar.");

        await using var upd = new NpgsqlCommand("""
            UPDATE contas_pagar
               SET situacao = 'CANCELADA',
                   data_ultima_alteracao = CURRENT_TIMESTAMP
             WHERE nota_numero = @numero
               AND nota_modelo = @modelo
               AND nota_serie = @serie
               AND id_fornecedor = @idFornecedor
               AND situacao = 'PENDENTE'
            """, con, tx);

        AddKey(upd, numero, modelo, serie, idFornecedor);
        await upd.ExecuteNonQueryAsync();
    }

    private static void AddKey(NpgsqlCommand cmd, string numero, string modelo, string serie, int idFornecedor)
    {
        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@serie", serie);
        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);
    }

    private static ContasPagar Map(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        var conta = new ContasPagar
        {
            NotaNumero = rd.GetString(O("nota_numero")),
            NotaModelo = rd.GetString(O("nota_modelo")),
            NotaSerie = rd.GetString(O("nota_serie")),
            IdFornecedor = rd.GetInt32(O("id_fornecedor")),
            NumeroParcela = rd.GetInt32(O("numero_parcela")),
            TotalParcelas = rd.GetInt32(O("total_parcelas")),
            ValorOriginal = rd.GetDecimal(O("valor_original")),
            ValorPago = rd.GetDecimal(O("valor_pago")),
            ValorDesconto = rd.GetDecimal(O("valor_desconto")),
            ValorJuros = rd.GetDecimal(O("valor_juros")),
            ValorMulta = rd.GetDecimal(O("valor_multa")),
            PercentualJuros = rd.GetDecimal(O("percentual_juros")),
            PercentualMulta = rd.GetDecimal(O("percentual_multa")),
            PercentualDesconto = rd.GetDecimal(O("percentual_desconto")),
            ValorTotal = rd.GetDecimal(O("valor_total")),
            DataEmissao = rd.GetDateTime(O("data_emissao")),
            DataVencimento = rd.GetDateTime(O("data_vencimento")),
            DataPagamento = rd.IsDBNull(O("data_pagamento")) ? null : rd.GetDateTime(O("data_pagamento")),
            IdFormaPagamento = rd.IsDBNull(O("id_forma_pagamento")) ? null : rd.GetInt32(O("id_forma_pagamento")),
            Situacao = rd.GetString(O("situacao")),
            Observacoes = rd.IsDBNull(O("observacoes")) ? null : rd.GetString(O("observacoes")),
            DataCriacao = rd.GetDateTime(O("data_criacao")),
            DataUltimaAlteracao = rd.GetDateTime(O("data_ultima_alteracao")),
            IdUsuarioUltimaAlteracao = rd.IsDBNull(O("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(O("id_usuario_ultima_alteracao"))
        };

        if (!rd.IsDBNull(O("forn_nome")))
        {
            conta.Fornecedor = new Fornecedores
            {
                IdFornecedor = rd.GetInt32(O("forn_id")),
                Fornecedor = rd.GetString(O("forn_nome")),
                Ativo = !rd.IsDBNull(O("forn_ativo")) && rd.GetBoolean(O("forn_ativo"))
            };
        }

        return conta;
    }
}
