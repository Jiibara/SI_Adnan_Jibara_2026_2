using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class CondicoesPagamentoRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_condicao_pagamento, condicao_pagamento, numero_parcela, " +
        "percentual_juro, percentual_multa, percentual_desconto, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<CondicaoPagamentos>> ListarAsync()
    {
        var lista = new List<CondicaoPagamentos>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM condicoes_pagamentos ORDER BY id_condicao_pagamento ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        // Parcelas de todas as condições numa consulta só (não uma por condição).
        var parcelas = (await ListarParcelasAsync(lista.Select(c => c.IdCondicaoPagamento).ToArray()))
            .ToLookup(p => p.IdCondicaoPagamento);

        foreach (var c in lista)
            c.Parcelas = parcelas[c.IdCondicaoPagamento].ToList();

        return lista;
    }

    public async Task<CondicaoPagamentos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM condicoes_pagamentos WHERE id_condicao_pagamento = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var c = Mapear(rd);
        await rd.CloseAsync();

        c.Parcelas = (await ListarParcelasAsync(c.IdCondicaoPagamento)).ToList();
        return c;
    }

    public async Task<CondicaoPagamentos> InserirAsync(CondicaoPagamentos c)
    {
        ValidarParcelasParaPersistencia(c);

        c.IdCondicaoPagamento = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO condicoes_pagamentos
                    (condicao_pagamento, numero_parcela, percentual_juro, percentual_multa, percentual_desconto, ativo)
                VALUES
                    (@condicao, @numeroParcela, @juro, @multa, @desconto, @ativo)
                RETURNING id_condicao_pagamento;
                """, con, tx);

            Parametros(cmd, c);
            var idCondicao = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            await SalvarParcelasAsync(con, tx, idCondicao, c.Parcelas);
            return idCondicao;
        });

        await ConfirmarParcelasGravadasAsync(c.IdCondicaoPagamento, c.Parcelas!.Count);
        return c;
    }

    public async Task AtualizarAsync(CondicaoPagamentos c)
    {
        ValidarParcelasParaPersistencia(c);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE condicoes_pagamentos
                   SET condicao_pagamento = @condicao,
                       numero_parcela = @numeroParcela,
                       percentual_juro = @juro,
                       percentual_multa = @multa,
                       percentual_desconto = @desconto,
                       ativo = @ativo
                 WHERE id_condicao_pagamento = @id;
                """, con, tx);

            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCondicaoPagamento);
            await cmd.ExecuteNonQueryAsync();

            await using var del = new NpgsqlCommand(
                "DELETE FROM parcelas WHERE id_condicao_pagamento = @id", con, tx);
            del.Parameters.AddWithValue("@id", c.IdCondicaoPagamento);
            await del.ExecuteNonQueryAsync();

            await SalvarParcelasAsync(con, tx, c.IdCondicaoPagamento, c.Parcelas);
        });

        await ConfirmarParcelasGravadasAsync(c.IdCondicaoPagamento, c.Parcelas!.Count);
    }

    public async Task ExcluirAsync(int id)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var delParcelas = new NpgsqlCommand(
                "DELETE FROM parcelas WHERE id_condicao_pagamento = @id", con, tx);
            delParcelas.Parameters.AddWithValue("@id", id);
            await delParcelas.ExecuteNonQueryAsync();

            await using var cmd = new NpgsqlCommand(
                "DELETE FROM condicoes_pagamentos WHERE id_condicao_pagamento = @id", con, tx);
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync();
        });
    }

    private static void ValidarParcelasParaPersistencia(CondicaoPagamentos c)
    {
        if (c.Parcelas is null || c.Parcelas.Count == 0)
            throw new InvalidOperationException("A condição de pagamento precisa ter ao menos uma parcela para ser salva.");

        if (c.NumeroParcela != c.Parcelas.Count)
            throw new InvalidOperationException("O número de parcelas configurado não corresponde às parcelas enviadas.");

        if (c.Parcelas.Any(p => p.NumeroParcela <= 0 || p.Dias < 0 || p.Percentual <= 0 || p.Percentual > 100 || p.IdFormaPagamento <= 0))
            throw new InvalidOperationException("Uma ou mais parcelas possuem dados inválidos ou não têm forma de pagamento selecionada.");

        if (decimal.Round(c.Parcelas.Sum(p => p.Percentual), 2) != 100m)
            throw new InvalidOperationException("A soma dos percentuais das parcelas deve ser 100%.");
    }

    private async Task ConfirmarParcelasGravadasAsync(int idCondicaoPagamento, int quantidadeEsperada)
    {
        var gravadas = (await ListarParcelasAsync(idCondicaoPagamento)).Count();

        if (gravadas != quantidadeEsperada)
            throw new InvalidOperationException($"A condição {idCondicaoPagamento} deveria ter {quantidadeEsperada} parcela(s), mas somente {gravadas} foram encontradas após salvar.");
    }

    private static async Task SalvarParcelasAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int idCondicaoPagamento,
        ICollection<Parcelas>? parcelas)
    {
        if (parcelas == null || parcelas.Count == 0) return;

        foreach (var p in parcelas)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO parcelas
                    (id_condicao_pagamento, numero_parcela, percentual, dias, id_forma_pagamento)
                VALUES
                    (@idCondicao, @numeroParcela, @percentual, @dias, @idFormaPagamento);
                """, con, tx);

            cmd.Parameters.AddWithValue("@idCondicao", idCondicaoPagamento);
            cmd.Parameters.AddWithValue("@numeroParcela", p.NumeroParcela);
            cmd.Parameters.AddWithValue("@percentual", p.Percentual);
            cmd.Parameters.AddWithValue("@dias", p.Dias);
            cmd.Parameters.AddWithValue("@idFormaPagamento", (object?)p.IdFormaPagamento ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
            p.IdCondicaoPagamento = idCondicaoPagamento;
        }
    }

    private async Task<IEnumerable<Parcelas>> ListarParcelasAsync(params int[] idsCondicaoPagamento)
    {
        var lista = new List<Parcelas>();
        if (idsCondicaoPagamento.Length == 0) return lista;

        await using var cmd = db.CreateCommand("""
            SELECT p.id_condicao_pagamento, p.numero_parcela, p.percentual, p.dias,
                   p.id_forma_pagamento, f.forma_pagamento, f.ativo AS forma_ativa,
                   p.data_criacao, p.data_ultima_alteracao, p.id_usuario_ultima_alteracao
            FROM parcelas p
            LEFT JOIN formas_pagamentos f ON f.id_forma_pagamento = p.id_forma_pagamento
            WHERE p.id_condicao_pagamento = ANY(@ids)
            ORDER BY p.id_condicao_pagamento, p.numero_parcela ASC;
            """);

        cmd.Parameters.AddWithValue("@ids", idsCondicaoPagamento);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearParcela(rd));

        return lista;
    }

    private static void Parametros(NpgsqlCommand cmd, CondicaoPagamentos c)
    {
        cmd.Parameters.AddWithValue("@condicao", c.CondicaoPagamento);
        cmd.Parameters.AddWithValue("@numeroParcela", c.Parcelas?.Count ?? c.NumeroParcela);
        cmd.Parameters.AddWithValue("@juro", c.PercentualJuro);
        cmd.Parameters.AddWithValue("@multa", c.PercentualMulta);
        cmd.Parameters.AddWithValue("@desconto", c.PercentualDesconto);
        cmd.Parameters.AddWithValue("@ativo", (object?)c.Ativo ?? DBNull.Value);
    }

    private static CondicaoPagamentos Mapear(NpgsqlDataReader rd) => new()
    {
        IdCondicaoPagamento = rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
        CondicaoPagamento = rd.GetString(rd.GetOrdinal("condicao_pagamento")),
        NumeroParcela = rd.IsDBNull(rd.GetOrdinal("numero_parcela")) ? 0 : rd.GetInt32(rd.GetOrdinal("numero_parcela")),
        PercentualJuro = rd.IsDBNull(rd.GetOrdinal("percentual_juro")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_juro")),
        PercentualMulta = rd.IsDBNull(rd.GetOrdinal("percentual_multa")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_multa")),
        PercentualDesconto = rd.IsDBNull(rd.GetOrdinal("percentual_desconto")) ? 0 : rd.GetDecimal(rd.GetOrdinal("percentual_desconto")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };

    private static Parcelas MapearParcela(NpgsqlDataReader rd) => new()
    {
        IdCondicaoPagamento = rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
        NumeroParcela = rd.GetInt32(rd.GetOrdinal("numero_parcela")),
        Percentual = rd.GetDecimal(rd.GetOrdinal("percentual")),
        Dias = rd.GetInt32(rd.GetOrdinal("dias")),
        IdFormaPagamento = rd.IsDBNull(rd.GetOrdinal("id_forma_pagamento")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_forma_pagamento")),
        FormaPagamento = rd.IsDBNull(rd.GetOrdinal("forma_pagamento")) ? null : new FormasPagamento
        {
            IdFormaPagamento = rd.GetInt32(rd.GetOrdinal("id_forma_pagamento")),
            FormaPagamento = rd.GetString(rd.GetOrdinal("forma_pagamento")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("forma_ativa")) ? null : rd.GetBoolean(rd.GetOrdinal("forma_ativa"))
        },
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}   