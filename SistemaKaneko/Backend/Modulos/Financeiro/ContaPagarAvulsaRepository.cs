using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

// Regras de situação:
//  - Toda conta nasce PENDENTE, sem pagamento registrado.
//  - Só PagarAsync registra pagamento (valor pago, juros, multa, desconto, data) e muda para PAGA.
//  - AtualizarAsync altera apenas os dados planejados (valores, datas, forma prevista, observações).
// Toda gravação passa por Banco.TransacaoAsync (auditoria) e trava a linha com FOR UPDATE
// antes de conferir a situação, para que dois usuários não alterem a mesma parcela ao mesmo tempo.
public class ContaPagarAvulsaRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT
            nota_numero AS "NotaNumero",
            nota_serie AS "NotaSerie",
            nota_modelo AS "NotaModelo",
            id_fornecedor AS "IdFornecedor",
            numero_parcela AS "NumeroParcela",
            total_parcelas AS "TotalParcelas",
            valor_original AS "ValorOriginal",
            valor_pago AS "ValorPago",
            valor_desconto AS "ValorDesconto",
            valor_juros AS "ValorJuros",
            valor_multa AS "ValorMulta",
            percentual_desconto AS "PercentualDesconto",
            percentual_juros AS "PercentualJuros",
            percentual_multa AS "PercentualMulta",
            valor_total AS "ValorTotal",
            data_emissao AS "DataEmissao",
            data_vencimento AS "DataVencimento",
            data_pagamento AS "DataPagamento",
            id_forma_pagamento AS "IdFormaPagamento",
            id_condicao_pagamento AS "IdCondicaoPagamento",
            situacao AS "Situacao",
            observacoes AS "Observacoes"
        FROM public.contas_pagar_avulsa
        """;

    private const string WhereChave = """

        WHERE nota_numero = @notaNumero
          AND nota_modelo = @notaModelo
          AND nota_serie = @notaSerie
          AND id_fornecedor = @idFornecedor
          AND numero_parcela = @numeroParcela
        """;

    // ===================== Consultas =====================

    // desde: corta as parcelas que venceram antes dessa data (Utils/Periodo); PENDENTE aparece sempre. null = todas.
    public async Task<List<ContasPagarAvulsa>> ListarAsync(DateTime? desde = null)
    {
        var lista = new List<ContasPagarAvulsa>();

        await using var cmd = db.CreateCommand(SelectBase + """

            WHERE @desde IS NULL OR data_vencimento >= @desde OR situacao IN ('PENDENTE', 'PARCIAL')
            ORDER BY data_vencimento, nota_numero, numero_parcela
            """);
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    // Situação exibida na tela, igual a Telas/ContaAvulsa.Situacao: PAGA/PARCIAL também pelo valor pago,
    // VENCIDA = pendente com vencimento passado.
    private const string SituacaoExibida = """
        CASE WHEN upper(situacao) = 'CANCELADA' THEN 'CANCELADA'
             WHEN upper(situacao) = 'PAGA' OR (valor_original > 0 AND valor_pago >= valor_original) THEN 'PAGA'
             WHEN upper(situacao) = 'PARCIAL' OR (valor_pago > 0 AND valor_pago < valor_original) THEN 'PARCIAL'
             WHEN data_vencimento < CURRENT_DATE THEN 'VENCIDA'
             ELSE 'PENDENTE' END
        """;

    // Página da lista (tela de contas avulsas): pesquisa em nota, fornecedor, parcela e situação; filtros de
    // fornecedor, situação exibida e faixa de vencimento; período pelo vencimento, com PENDENTE/PARCIAL sempre.
    // Soma = valor em aberto (total − pago das parcelas não pagas nem canceladas) de tudo o que atende ao filtro.
    public Task<ResultadoPaginado<ContasPagarAvulsa>> ListarPaginaAsync(
        ConsultaPaginada consulta,
        int? idFornecedor = null,
        string? situacao = null,
        DateTime? vencimentoInicial = null,
        DateTime? vencimentoFinal = null) =>
        ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            $"""
            (@desde IS NULL OR data_vencimento >= @desde OR situacao IN ('PENDENTE', 'PARCIAL'))
            AND (@idFornecedor IS NULL OR id_fornecedor = @idFornecedor)
            AND (@situacao IS NULL OR ({SituacaoExibida}) = @situacao)
            AND (@vencimentoInicial IS NULL OR data_vencimento >= @vencimentoInicial)
            AND (@vencimentoFinal IS NULL OR data_vencimento <= @vencimentoFinal)
            AND (@termo IS NULL OR concat_ws(' ', nota_numero, nota_modelo, nota_serie, id_fornecedor,
                    (SELECT f.fornecedor FROM fornecedores f WHERE f.id_fornecedor = contas_pagar_avulsa.id_fornecedor),
                    numero_parcela, total_parcelas, {SituacaoExibida}) ILIKE @termo)
            """,
            "data_vencimento, nota_numero, numero_parcela",
            consulta,
            Map,
            cmd =>
            {
                cmd.Parameters.Add(new NpgsqlParameter("@idFornecedor", NpgsqlTypes.NpgsqlDbType.Integer) { Value = (object?)idFornecedor ?? DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("@situacao", NpgsqlTypes.NpgsqlDbType.Text) { Value = string.IsNullOrWhiteSpace(situacao) ? DBNull.Value : situacao });
                cmd.Parameters.Add(new NpgsqlParameter("@vencimentoInicial", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)vencimentoInicial?.Date ?? DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("@vencimentoFinal", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)vencimentoFinal?.Date ?? DBNull.Value });
            },
            soma: """
                sum(GREATEST(0, "ValorTotal" - "ValorPago"))
                    FILTER (WHERE upper("Situacao") NOT IN ('CANCELADA', 'PAGA')
                              AND NOT ("ValorOriginal" > 0 AND "ValorPago" >= "ValorOriginal"))
                """);

    public async Task<ContasPagarAvulsa?> ObterAsync(
        string notaNumero, string notaModelo, string notaSerie, int idFornecedor, int numeroParcela)
    {
        await using var cmd = db.CreateCommand(SelectBase + WhereChave);
        AddChave(cmd, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Map(rd) : null;
    }

    public async Task<List<ContasPagarAvulsa>> ListarPorFornecedorAsync(int idFornecedor)
    {
        var lista = new List<ContasPagarAvulsa>();

        await using var cmd = db.CreateCommand(
            SelectBase + "\nWHERE id_fornecedor = @idFornecedor\nORDER BY data_vencimento, nota_numero, numero_parcela");

        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Map(rd));

        return lista;
    }

    // ===================== Inclusão =====================

    public async Task<ContasPagarAvulsa> InserirAsync(ContasPagarAvulsa body)
    {
        PrepararNova(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await InserirAsync(con, tx, body);
        });

        return body;
    }

    public async Task<List<ContasPagarAvulsa>> InserirVariasAsync(IReadOnlyList<ContasPagarAvulsa> contas)
    {
        if (contas is null || contas.Count == 0)
            throw new InvalidOperationException("Informe ao menos uma parcela.");

        foreach (var conta in contas)
            PrepararNova(conta);

        var primeira = contas[0];

        if (contas.Any(c =>
                c.NotaNumero != primeira.NotaNumero ||
                c.NotaModelo != primeira.NotaModelo ||
                c.NotaSerie != primeira.NotaSerie ||
                c.IdFornecedor != primeira.IdFornecedor ||
                c.TotalParcelas != primeira.TotalParcelas))
            throw new InvalidOperationException(
                "Todas as parcelas devem pertencer à mesma nota e fornecedor.");

        if (contas.Select(c => c.NumeroParcela).Distinct().Count() != contas.Count)
            throw new InvalidOperationException("Há parcelas com o mesmo número.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            foreach (var conta in contas)
                await InserirAsync(con, tx, conta);
        });

        return contas.ToList();
    }

    // ===================== Alteração / exclusão =====================

    // Altera só os dados planejados. Situação e campos de pagamento são ignorados:
    // pagamento é sempre registrado por PagarAsync.
    public async Task AtualizarAsync(ContasPagarAvulsa body)
    {
        NormalizarDadosPlanejados(body);
        Validar(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var atual = await TravarAsync(con, tx,
                body.NotaNumero, body.NotaModelo, body.NotaSerie, body.IdFornecedor, body.NumeroParcela);

            ExigirSemPagamento(atual, "editada");

            await using var cmd = new NpgsqlCommand("""
                UPDATE public.contas_pagar_avulsa
                   SET total_parcelas = @totalParcelas,
                       valor_original = @valorOriginal,
                       percentual_juros = @percentualJuros,
                       percentual_multa = @percentualMulta,
                       percentual_desconto = @percentualDesconto,
                       valor_total = @valorOriginal,
                       data_emissao = @dataEmissao,
                       data_vencimento = @dataVencimento,
                       id_forma_pagamento = @idFormaPagamento,
                       observacoes = @observacoes
                """ + WhereChave, con, tx);

            AddChave(cmd, body.NotaNumero, body.NotaModelo, body.NotaSerie, body.IdFornecedor, body.NumeroParcela);
            cmd.Parameters.AddWithValue("@totalParcelas", body.TotalParcelas);
            cmd.Parameters.AddWithValue("@valorOriginal", body.ValorOriginal);
            cmd.Parameters.AddWithValue("@percentualJuros", body.PercentualJuros);
            cmd.Parameters.AddWithValue("@percentualMulta", body.PercentualMulta);
            cmd.Parameters.AddWithValue("@percentualDesconto", body.PercentualDesconto);
            cmd.Parameters.AddWithValue("@dataEmissao", body.DataEmissao.Date);
            cmd.Parameters.AddWithValue("@dataVencimento", body.DataVencimento.Date);
            cmd.Parameters.AddWithValue("@idFormaPagamento", (object?)body.IdFormaPagamento ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@observacoes", (object?)body.Observacoes ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(
        string notaNumero, string notaModelo, string notaSerie, int idFornecedor, int numeroParcela)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            var atual = await TravarAsync(con, tx, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);

            if (atual.ValorPago > 0 || EhSituacao(atual, "PAGA") || EhSituacao(atual, "PARCIAL"))
                throw new InvalidOperationException("Uma conta com pagamento registrado não pode ser excluída.");

            await using var cmd = new NpgsqlCommand(
                "DELETE FROM public.contas_pagar_avulsa" + WhereChave, con, tx);

            AddChave(cmd, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);
            await cmd.ExecuteNonQueryAsync();
        });
    }

    // ===================== Pagamento =====================

    public async Task<ContasPagarAvulsa> PagarAsync(
        string notaNumero,
        string notaModelo,
        string notaSerie,
        int idFornecedor,
        int numeroParcela,
        DateTime dataPagamento,
        int? idFormaPagamento)
    {
        if (!idFormaPagamento.HasValue || idFormaPagamento.Value <= 0)
            throw new InvalidOperationException("Informe a forma de pagamento.");

        var pagamento = dataPagamento.Date;

        if (pagamento > DateTime.Today)
            throw new InvalidOperationException("A data de pagamento não pode ser futura.");

        return await banco.TransacaoAsync(async (con, tx) =>
        {
            var conta = await TravarAsync(con, tx, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);

            if (EhSituacao(conta, "PAGA"))
                throw new InvalidOperationException("Esta parcela já foi paga.");

            if (EhSituacao(conta, "CANCELADA"))
                throw new InvalidOperationException("Uma parcela cancelada não pode ser paga.");

            if (pagamento < conta.DataEmissao.Date)
                throw new InvalidOperationException(
                    "A data de pagamento não pode ser anterior à data de emissão.");

            // Mesma conta que a tela mostra antes de confirmar.
            var (desconto, juros, multa, valorFinal, _) = SistemaKaneko.Utils.EncargosPagamento.Calcular(
                conta.ValorOriginal,
                conta.DataVencimento,
                pagamento,
                conta.PercentualJuros,
                conta.PercentualMulta,
                conta.PercentualDesconto);

            if (valorFinal <= 0)
                throw new InvalidOperationException("O valor final do pagamento deve ser maior que zero.");

            await using var cmd = new NpgsqlCommand("""
                UPDATE public.contas_pagar_avulsa
                   SET valor_pago = @valorTotal,
                       valor_desconto = @valorDesconto,
                       valor_juros = @valorJuros,
                       valor_multa = @valorMulta,
                       valor_total = @valorTotal,
                       data_pagamento = @dataPagamento,
                       id_forma_pagamento = @idFormaPagamento,
                       situacao = 'PAGA'
                """ + WhereChave, con, tx);

            AddChave(cmd, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);
            cmd.Parameters.AddWithValue("@valorDesconto", desconto);
            cmd.Parameters.AddWithValue("@valorJuros", juros);
            cmd.Parameters.AddWithValue("@valorMulta", multa);
            cmd.Parameters.AddWithValue("@valorTotal", valorFinal);
            cmd.Parameters.AddWithValue("@dataPagamento", pagamento);
            cmd.Parameters.AddWithValue("@idFormaPagamento", idFormaPagamento.Value);

            await cmd.ExecuteNonQueryAsync();

            conta.ValorPago = valorFinal;
            conta.ValorDesconto = desconto;
            conta.ValorJuros = juros;
            conta.ValorMulta = multa;
            conta.ValorTotal = valorFinal;
            conta.DataPagamento = pagamento;
            conta.IdFormaPagamento = idFormaPagamento.Value;
            conta.Situacao = "PAGA";
            return conta;
        });
    }

    // ===================== Cancelamento =====================

    // Cancela todas as parcelas da conta (mesma nota e fornecedor).
    public async Task CancelarAsync(string notaNumero, string notaModelo, string notaSerie, int idFornecedor)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            var total = 0;
            var pagas = 0;
            var abertas = 0;

            await using (var consulta = new NpgsqlCommand("""
                SELECT situacao, valor_pago
                  FROM public.contas_pagar_avulsa
                 WHERE nota_numero = @notaNumero
                   AND nota_modelo = @notaModelo
                   AND nota_serie = @notaSerie
                   AND id_fornecedor = @idFornecedor
                   FOR UPDATE
                """, con, tx))
            {
                AddNota(consulta, notaNumero, notaModelo, notaSerie, idFornecedor);

                await using var rd = await consulta.ExecuteReaderAsync();

                while (await rd.ReadAsync())
                {
                    total++;

                    var situacao = rd.GetString(0);

                    if (situacao == "PAGA" || rd.GetDecimal(1) > 0)
                        pagas++;

                    if (situacao != "CANCELADA")
                        abertas++;
                }
            }

            if (total == 0)
                throw new InvalidOperationException("Conta a pagar avulsa não encontrada.");

            if (pagas > 0)
                throw new InvalidOperationException("Não é possível cancelar: existe parcela paga nesta conta.");

            if (abertas == 0)
                throw new InvalidOperationException("Esta conta já está cancelada.");

            await using var cmd = new NpgsqlCommand("""
                UPDATE public.contas_pagar_avulsa
                   SET situacao = 'CANCELADA'
                 WHERE nota_numero = @notaNumero
                   AND nota_modelo = @notaModelo
                   AND nota_serie = @notaSerie
                   AND id_fornecedor = @idFornecedor
                   AND situacao <> 'CANCELADA'
                """, con, tx);

            AddNota(cmd, notaNumero, notaModelo, notaSerie, idFornecedor);
            await cmd.ExecuteNonQueryAsync();
        });
    }

    // ===================== Auxiliares =====================

    // Lê a parcela travando a linha até o fim da transação.
    private static async Task<ContasPagarAvulsa> TravarAsync(
        NpgsqlConnection con, NpgsqlTransaction tx,
        string notaNumero, string notaModelo, string notaSerie, int idFornecedor, int numeroParcela)
    {
        await using var cmd = new NpgsqlCommand(SelectBase + WhereChave + "\nFOR UPDATE", con, tx);
        AddChave(cmd, notaNumero, notaModelo, notaSerie, idFornecedor, numeroParcela);

        await using var rd = await cmd.ExecuteReaderAsync();

        if (!await rd.ReadAsync())
            throw new InvalidOperationException("Conta a pagar avulsa não encontrada.");

        return Map(rd);
    }

    private static bool EhSituacao(ContasPagarAvulsa c, string situacao) =>
        string.Equals(c.Situacao, situacao, StringComparison.OrdinalIgnoreCase);

    private static void ExigirSemPagamento(ContasPagarAvulsa c, string acao)
    {
        if (EhSituacao(c, "CANCELADA"))
            throw new InvalidOperationException($"Uma conta cancelada não pode ser {acao}.");

        if (c.ValorPago > 0 || EhSituacao(c, "PAGA") || EhSituacao(c, "PARCIAL"))
            throw new InvalidOperationException($"Uma conta com pagamento registrado não pode ser {acao}.");
    }

    private static async Task InserirAsync(NpgsqlConnection con, NpgsqlTransaction tx, ContasPagarAvulsa body)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO public.contas_pagar_avulsa (
                nota_numero, nota_modelo, nota_serie, id_fornecedor,
                numero_parcela, total_parcelas,
                valor_original, valor_pago, valor_desconto, valor_juros, valor_multa,
                percentual_juros, percentual_multa, percentual_desconto, valor_total,
                data_emissao, data_vencimento, data_pagamento,
                id_forma_pagamento, id_condicao_pagamento, situacao, observacoes
            )
            VALUES (
                @notaNumero, @notaModelo, @notaSerie, @idFornecedor,
                @numeroParcela, @totalParcelas,
                @valorOriginal, 0, 0, 0, 0,
                @percentualJuros, @percentualMulta, @percentualDesconto, @valorOriginal,
                @dataEmissao, @dataVencimento, NULL,
                @idFormaPagamento, @idCondicaoPagamento, 'PENDENTE', @observacoes
            )
            """, con, tx);

        AddChave(cmd, body.NotaNumero, body.NotaModelo, body.NotaSerie, body.IdFornecedor, body.NumeroParcela);
        cmd.Parameters.AddWithValue("@totalParcelas", body.TotalParcelas);
        cmd.Parameters.AddWithValue("@valorOriginal", body.ValorOriginal);
        cmd.Parameters.AddWithValue("@percentualJuros", body.PercentualJuros);
        cmd.Parameters.AddWithValue("@percentualMulta", body.PercentualMulta);
        cmd.Parameters.AddWithValue("@percentualDesconto", body.PercentualDesconto);
        cmd.Parameters.AddWithValue("@dataEmissao", body.DataEmissao.Date);
        cmd.Parameters.AddWithValue("@dataVencimento", body.DataVencimento.Date);
        cmd.Parameters.AddWithValue("@idFormaPagamento", (object?)body.IdFormaPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCondicaoPagamento", (object?)body.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@observacoes", (object?)body.Observacoes ?? DBNull.Value);

        try
        {
            await cmd.ExecuteNonQueryAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new InvalidOperationException(
                $"A parcela {body.NumeroParcela} desta conta a pagar avulsa já está cadastrada.");
        }
    }

    // Conta nova: sempre PENDENTE e sem pagamento, independente do que vier no objeto.
    private static void PrepararNova(ContasPagarAvulsa b)
    {
        NormalizarDadosPlanejados(b);
        Validar(b);

        if (b.IdCondicaoPagamento is null or <= 0)
            throw new InvalidOperationException("Selecione a condição de pagamento.");

        b.Situacao = "PENDENTE";
        b.ValorPago = 0;
        b.ValorDesconto = 0;
        b.ValorJuros = 0;
        b.ValorMulta = 0;
        b.ValorTotal = b.ValorOriginal;
        b.DataPagamento = null;
    }

    private static void NormalizarDadosPlanejados(ContasPagarAvulsa b)
    {
        b.NotaNumero = (b.NotaNumero ?? string.Empty).Trim();
        b.NotaModelo = (b.NotaModelo ?? string.Empty).Trim();
        b.NotaSerie = (b.NotaSerie ?? string.Empty).Trim();
        b.Observacoes = string.IsNullOrWhiteSpace(b.Observacoes) ? null : b.Observacoes.Trim();
        b.ValorOriginal = Math.Round(b.ValorOriginal, 2, MidpointRounding.AwayFromZero);
    }

    private static void Validar(ContasPagarAvulsa b)
    {
        if (b.IdFornecedor <= 0)
            throw new InvalidOperationException("Informe o fornecedor.");

        if (b.NotaNumero.Length == 0)
            throw new InvalidOperationException("Informe o número da nota.");

        if (b.NotaModelo.Length == 0)
            throw new InvalidOperationException("Informe o modelo da nota.");

        if (b.NotaSerie.Length == 0)
            throw new InvalidOperationException("Informe a série da nota.");

        if (b.NumeroParcela <= 0)
            throw new InvalidOperationException("O número da parcela deve ser maior que zero.");

        if (b.TotalParcelas <= 0)
            throw new InvalidOperationException("O total de parcelas deve ser maior que zero.");

        if (b.NumeroParcela > b.TotalParcelas)
            throw new InvalidOperationException(
                "O número da parcela não pode ser maior que o total de parcelas.");

        if (b.ValorOriginal <= 0)
            throw new InvalidOperationException("O valor da parcela deve ser maior que zero.");

        if (b.PercentualJuros < 0 || b.PercentualMulta < 0 || b.PercentualDesconto < 0)
            throw new InvalidOperationException("Os percentuais não podem ser negativos.");

        if (b.DataEmissao == default)
            throw new InvalidOperationException("Informe a data de emissão.");

        if (b.DataVencimento == default)
            throw new InvalidOperationException("Informe a data de vencimento.");

        if (b.DataVencimento.Date < b.DataEmissao.Date)
            throw new InvalidOperationException(
                "A data de vencimento não pode ser anterior à data de emissão.");

        if (b.IdFormaPagamento is null or <= 0)
            throw new InvalidOperationException("Selecione a forma de pagamento.");
    }

    private static void AddNota(NpgsqlCommand cmd, string notaNumero, string notaModelo, string notaSerie, int idFornecedor)
    {
        cmd.Parameters.AddWithValue("@notaNumero", notaNumero);
        cmd.Parameters.AddWithValue("@notaModelo", notaModelo);
        cmd.Parameters.AddWithValue("@notaSerie", notaSerie);
        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);
    }

    private static void AddChave(
        NpgsqlCommand cmd, string notaNumero, string notaModelo, string notaSerie, int idFornecedor, int numeroParcela)
    {
        AddNota(cmd, notaNumero, notaModelo, notaSerie, idFornecedor);
        cmd.Parameters.AddWithValue("@numeroParcela", numeroParcela);
    }

    private static ContasPagarAvulsa Map(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        return new ContasPagarAvulsa
        {
            NotaNumero = rd.GetString(O("NotaNumero")),
            NotaSerie = rd.GetString(O("NotaSerie")),
            NotaModelo = rd.GetString(O("NotaModelo")),
            IdFornecedor = rd.GetInt32(O("IdFornecedor")),
            NumeroParcela = rd.GetInt32(O("NumeroParcela")),
            TotalParcelas = rd.GetInt32(O("TotalParcelas")),
            ValorOriginal = rd.GetDecimal(O("ValorOriginal")),
            ValorPago = rd.GetDecimal(O("ValorPago")),
            ValorDesconto = rd.GetDecimal(O("ValorDesconto")),
            ValorJuros = rd.GetDecimal(O("ValorJuros")),
            ValorMulta = rd.GetDecimal(O("ValorMulta")),
            PercentualDesconto = rd.GetDecimal(O("PercentualDesconto")),
            PercentualJuros = rd.GetDecimal(O("PercentualJuros")),
            PercentualMulta = rd.GetDecimal(O("PercentualMulta")),
            ValorTotal = rd.GetDecimal(O("ValorTotal")),
            DataEmissao = rd.GetDateTime(O("DataEmissao")),
            DataVencimento = rd.GetDateTime(O("DataVencimento")),
            DataPagamento = rd.IsDBNull(O("DataPagamento")) ? null : rd.GetDateTime(O("DataPagamento")),
            IdFormaPagamento = rd.IsDBNull(O("IdFormaPagamento")) ? null : rd.GetInt32(O("IdFormaPagamento")),
            IdCondicaoPagamento = rd.IsDBNull(O("IdCondicaoPagamento")) ? null : rd.GetInt32(O("IdCondicaoPagamento")),
            Situacao = rd.GetString(O("Situacao")),
            Observacoes = rd.IsDBNull(O("Observacoes")) ? null : rd.GetString(O("Observacoes"))
        };
    }
}
