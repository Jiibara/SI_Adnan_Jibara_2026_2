
using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public class NotaSaidaRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT n.*,
               c.id_cliente AS cli_id,
               c.cliente AS cli_nome,
               c.ativo AS cli_ativo,
               cp.id_condicao_pagamento AS cond_id,
               cp.condicao_pagamento AS cond_nome,
               t.id_transportador AS transp_id,
               t.transportador AS transp_nome,
               t.ativo AS transp_ativo
          FROM notas_saida n
          LEFT JOIN clientes c ON c.id_cliente = n.id_cliente
          LEFT JOIN condicoes_pagamentos cp ON cp.id_condicao_pagamento = n.id_condicao_pagamento
          LEFT JOIN transportadores t ON t.id_transportador = n.id_transportador
        """;

    private const string SelectItens = """
        SELECT pi.*,
               p.id_produto AS prod_id,
               p.produto AS prod_nome,
               p.unidade AS prod_unidade,
               p.ativo AS prod_ativo
          FROM produtos_nf_saida pi
          LEFT JOIN produtos p ON p.id_produto = pi.id_produto
         WHERE pi.numero = @numero
           AND pi.modelo = @modelo
           AND pi.serie = @serie
           AND pi.id_cliente = @idCliente
        """;

    private const string SelectServicos = """
        SELECT si.*,
               s.servico AS serv_nome,
               s.ativo AS serv_ativo
          FROM servicos_nf_saida si
          LEFT JOIN servicos s ON s.id_servico = si.id_servico
         WHERE si.numero = @numero
           AND si.modelo = @modelo
           AND si.serie = @serie
           AND si.id_cliente = @idCliente
         ORDER BY si.id_servico
        """;

    // Modelo e série padrão de cada tipo; o número é gerado ao salvar (sequencial por modelo + série).
    public static (string Modelo, string Serie) ModeloSeriePadrao(string tipoNota) =>
        tipoNota == TiposNotaSaida.Servico ? ("SE", "1") : ("55", "1");

    // desde: corta as notas emitidas antes dessa data (Utils/Periodo); PENDENTE aparece sempre. null = todas.
    public async Task<List<NotasSaidas>> ListarAsync(string? tipoNota = null, DateTime? desde = null)
    {
        var list = new List<NotasSaidas>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE (@tipoNota IS NULL OR n.tipo_nota = @tipoNota)
              AND (@desde IS NULL OR n.data_emissao >= @desde OR n.situacao = 'PENDENTE')
            ORDER BY n.modelo, n.serie, lpad(n.numero, 9, '0') DESC, n.id_cliente
            """);

        cmd.Parameters.Add(new NpgsqlParameter("@tipoNota", NpgsqlTypes.NpgsqlDbType.Varchar)
        {
            Value = (object?)tipoNota ?? DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            list.Add(Map(rd));

        return list;
    }

    // Página da lista (telas de nota de saída e de serviço): pesquisa em número, série, modelo, OS, cliente,
    // situação e emissão; período pela emissão, com PENDENTE sempre; mesma ordem da lista completa.
    public Task<ResultadoPaginado<NotasSaidas>> ListarPaginaAsync(string tipoNota, ConsultaPaginada consulta) =>
        ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            """
            n.tipo_nota = @tipoNota
            AND (@desde IS NULL OR n.data_emissao >= @desde OR n.situacao = 'PENDENTE')
            AND (@termo IS NULL OR concat_ws(' ', n.numero, n.serie, n.modelo, 'OS ' || n.numero_os, c.cliente,
                                             n.situacao, to_char(n.data_emissao, 'DD/MM/YYYY')) ILIKE @termo)
            """,
            "n.modelo, n.serie, lpad(n.numero, 9, '0') DESC, n.id_cliente",
            consulta,
            Map,
            cmd => cmd.Parameters.AddWithValue("@tipoNota", tipoNota));

    public async Task<List<NotasSaidas>> ListarPorClienteAsync(int idCliente)
    {
        var list = new List<NotasSaidas>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE n.id_cliente = @idCliente
            ORDER BY n.numero, n.modelo, n.serie
            """);

        cmd.Parameters.AddWithValue("@idCliente", idCliente);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            list.Add(Map(rd));

        return list;
    }

    public async Task<NotasSaidas?> ObterAsync(string numero, string modelo, string serie, int idCliente)
    {
        NotasSaidas? nota;

        await using (var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE n.numero = @numero
              AND n.modelo = @modelo
              AND n.serie = @serie
              AND n.id_cliente = @idCliente
            """))
        {
            AddKey(cmd, numero, modelo, serie, idCliente);

            await using var rd = await cmd.ExecuteReaderAsync();
            nota = await rd.ReadAsync() ? Map(rd) : null;
        }

        if (nota is null)
            return null;

        await using (var cmd = db.CreateCommand(SelectItens))
        {
            AddKey(cmd, numero, modelo, serie, idCliente);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                nota.Produtos.Add(MapItem(rd));
        }

        await using (var cmd = db.CreateCommand(SelectServicos))
        {
            AddKey(cmd, numero, modelo, serie, idCliente);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                nota.Servicos.Add(MapServico(rd));
        }

        return nota;
    }

    // O número da nota é gerado aqui (body.Numero é ignorado e preenchido no retorno).
    public async Task<NotasSaidas> InserirAsync(NotasSaidas body)
    {
        body.Situacao = "PENDENTE";
        ValidarItens(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            body.Numero = await ProximoNumeroAsync(con, tx, body.Modelo, body.Serie);

            if (body.NumeroOs is > 0)
                await ValidarOsAsync(con, tx, body);

            await using (var cmd = new NpgsqlCommand("""
                INSERT INTO notas_saida
                    (numero, serie, modelo, id_cliente, data_emissao, data_saida, tipo_frete,
                     valor_produtos, valor_frete, valor_seguro, outras_despesas, valor_desconto,
                     valor_total, id_condicao_pagamento, id_transportador, placa_veiculo,
                     observacoes, situacao, tipo_nota, numero_os)
                VALUES
                    (@numero, @serie, @modelo, @idCliente, @dataEmissao, @dataSaida, @tipoFrete,
                     @valorProdutos, @valorFrete, @valorSeguro, @outrasDespesas, @valorDesconto,
                     @valorTotal, @idCondicao, @idTransportador, @placaVeiculo,
                     @observacoes, @situacao, @tipoNota, @numeroOs)
                """, con, tx))
            {
                AddParams(cmd, body);
                await cmd.ExecuteNonQueryAsync();
            }

            await InserirItensAsync(con, tx, body);
        });

        return body;
    }

    public async Task AtualizarAsync(NotasSaidas body)
    {
        body.Situacao = "PENDENTE";

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var (situacao, tipoNota) = await TravarSituacaoAsync(con, tx, body.Numero, body.Modelo, body.Serie, body.IdCliente);

            if (!situacao.Equals("PENDENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota está com situação {situacao} e não pode mais ser editada.");

            // O tipo da nota não muda depois de criada.
            body.TipoNota = tipoNota;
            ValidarItens(body);

            if (body.NumeroOs is > 0)
                await ValidarOsAsync(con, tx, body);

            await using (var cmd = new NpgsqlCommand("""
                UPDATE notas_saida SET
                    data_emissao = @dataEmissao,
                    data_saida = @dataSaida,
                    tipo_frete = @tipoFrete,
                    valor_produtos = @valorProdutos,
                    valor_frete = @valorFrete,
                    valor_seguro = @valorSeguro,
                    outras_despesas = @outrasDespesas,
                    valor_desconto = @valorDesconto,
                    valor_total = @valorTotal,
                    id_condicao_pagamento = @idCondicao,
                    id_transportador = @idTransportador,
                    placa_veiculo = @placaVeiculo,
                    observacoes = @observacoes,
                    situacao = @situacao,
                    numero_os = @numeroOs
                WHERE numero = @numero
                  AND modelo = @modelo
                  AND serie = @serie
                  AND id_cliente = @idCliente
                """, con, tx))
            {
                AddParams(cmd, body);
                await cmd.ExecuteNonQueryAsync();
            }

            foreach (var tabela in new[] { "produtos_nf_saida", "servicos_nf_saida" })
            {
                await using var del = new NpgsqlCommand($"""
                    DELETE FROM {tabela}
                    WHERE numero = @numero
                      AND modelo = @modelo
                      AND serie = @serie
                      AND id_cliente = @idCliente
                    """, con, tx);

                AddKey(del, body.Numero, body.Modelo, body.Serie, body.IdCliente);
                await del.ExecuteNonQueryAsync();
            }

            await InserirItensAsync(con, tx, body);
        });
    }

    public async Task ConfirmarAsync(string numero, string modelo, string serie, int idCliente)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            var (situacao, tipoNota) = await TravarSituacaoAsync(con, tx, numero, modelo, serie, idCliente);

            if (!string.Equals(situacao, "PENDENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota não pode ser confirmada porque está com situação {situacao}.");

            var ehServico = tipoNota == TiposNotaSaida.Servico;
            var itens = new List<ProdutosNotaSaida>();
            var quantidadeItens = 0;

            await using (var cmd = new NpgsqlCommand(ehServico ? SelectServicos : SelectItens, con, tx))
            {
                AddKey(cmd, numero, modelo, serie, idCliente);

                await using var rd = await cmd.ExecuteReaderAsync();

                while (await rd.ReadAsync())
                {
                    quantidadeItens++;

                    if (!ehServico)
                        itens.Add(MapItem(rd));
                }
            }

            if (quantidadeItens == 0)
                throw new InvalidOperationException(ehServico
                    ? "A nota não pode ser confirmada porque não possui serviços."
                    : "A nota não pode ser confirmada porque não possui produtos.");

            int? idCondicao;
            decimal valorTotal;
            DateTime dataEmissao;

            await using (var cmd = new NpgsqlCommand("""
                SELECT id_condicao_pagamento, valor_total, data_emissao
                  FROM notas_saida
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_cliente = @idCliente
                """, con, tx))
            {
                AddKey(cmd, numero, modelo, serie, idCliente);

                await using var rd = await cmd.ExecuteReaderAsync();

                if (!await rd.ReadAsync())
                    throw new InvalidOperationException("Nota de saída não encontrada.");

                idCondicao = rd.IsDBNull(rd.GetOrdinal("id_condicao_pagamento")) ? null : rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento"));
                valorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total"));
                dataEmissao = rd.GetDateTime(rd.GetOrdinal("data_emissao"));
            }

            // Nota de serviço não movimenta estoque: a lista de produtos fica vazia.
            foreach (var item in itens)
            {
                if (item.Quantidade <= 0)
                    throw new InvalidOperationException(
                        $"A quantidade do produto {item.IdProduto} deve ser maior que zero.");

                await MovimentoEstoqueRepository.RegistrarSaidaAsync(
                    con,
                    tx,
                    numero,
                    modelo,
                    serie,
                    idCliente,
                    item.IdProduto,
                    item.Quantidade,
                    $"Saída da Nota {numero}/{serie} - Cliente {idCliente}");
            }

            await ContasReceberRepository.GerarContasDaNotaAsync(
                con,
                tx,
                numero,
                modelo,
                serie,
                idCliente,
                idCondicao,
                valorTotal,
                dataEmissao);

            await using (var cmd = new NpgsqlCommand("""
                UPDATE notas_saida
                   SET situacao = 'CONFERIDA',
                       data_saida = COALESCE(data_saida, CURRENT_DATE)
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_cliente = @idCliente
                   AND situacao = 'PENDENTE'
                """, con, tx))
            {
                AddKey(cmd, numero, modelo, serie, idCliente);

                var alteradas = await cmd.ExecuteNonQueryAsync();

                if (alteradas != 1)
                    throw new InvalidOperationException(
                        "Não foi possível confirmar a nota de saída.");
            }
        });
    }

    public async Task ExcluirAsync(string numero, string modelo, string serie, int idCliente)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            var (situacao, _) = await TravarSituacaoAsync(con, tx, numero, modelo, serie, idCliente);

            if (!situacao.Equals("PENDENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota está com situação {situacao} e não pode ser excluída.");

            await using var cmd = new NpgsqlCommand("""
                DELETE FROM notas_saida
                WHERE numero = @numero
                  AND modelo = @modelo
                  AND serie = @serie
                  AND id_cliente = @idCliente
                """, con, tx);

            AddKey(cmd, numero, modelo, serie, idCliente);
            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task CancelarAsync(string numero, string modelo, string serie, int idCliente, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("O motivo do cancelamento é obrigatório.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var (situacao, _) = await TravarSituacaoAsync(con, tx, numero, modelo, serie, idCliente);

            if (situacao.Equals("CANCELADA", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("A nota de saída já está cancelada.");

            if (situacao.Equals("CONFERIDA", StringComparison.OrdinalIgnoreCase))
            {
                await ContasReceberRepository.CancelarContasDaNotaAsync(
                    con, tx, numero, modelo, serie, idCliente);

                await MovimentoEstoqueRepository.RemoverSaidaAsync(
                    con, tx, numero, modelo, serie, idCliente);
            }

            await using (var cmd = new NpgsqlCommand("""
                UPDATE notas_saida
                   SET situacao = 'CANCELADA',
                       motivo_cancelamento = @motivo
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_cliente = @idCliente
                   AND situacao = @situacaoAtual
                """, con, tx))
            {
                cmd.Parameters.AddWithValue("@motivo", motivo.Trim());
                cmd.Parameters.AddWithValue("@situacaoAtual", situacao);
                AddKey(cmd, numero, modelo, serie, idCliente);

                if (await cmd.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException(
                        $"Não foi possível cancelar a nota de saída. Situação atual: {situacao}.");
            }
        });
    }

    // Trava a linha da nota até o fim da transação e devolve a situação e o tipo atuais.
    private static async Task<(string Situacao, string TipoNota)> TravarSituacaoAsync(
        NpgsqlConnection con, NpgsqlTransaction tx,
        string numero, string modelo, string serie, int idCliente)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT situacao, tipo_nota
              FROM notas_saida
             WHERE numero = @numero
               AND modelo = @modelo
               AND serie = @serie
               AND id_cliente = @idCliente
               FOR UPDATE
            """, con, tx);

        AddKey(cmd, numero, modelo, serie, idCliente);

        await using var rd = await cmd.ExecuteReaderAsync();

        if (!await rd.ReadAsync())
            throw new InvalidOperationException("Nota de saída não encontrada.");

        return (rd.IsDBNull(0) ? "PENDENTE" : rd.GetString(0), rd.GetString(1));
    }

    // Próximo número da nota para o modelo + série, começando em 1 e sem pular números.
    // O advisory lock serializa a numeração: duas notas salvas ao mesmo tempo não pegam o mesmo número.
    private static async Task<string> ProximoNumeroAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, string modelo, string serie)
    {
        await using (var trava = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('notas_saida|' || @modelo || '|' || @serie))", con, tx))
        {
            trava.Parameters.AddWithValue("@modelo", modelo);
            trava.Parameters.AddWithValue("@serie", serie);
            await trava.ExecuteNonQueryAsync();
        }

        await using var cmd = new NpgsqlCommand("""
            SELECT coalesce(max(numero::bigint), 0) + 1
              FROM notas_saida
             WHERE modelo = @modelo
               AND serie = @serie
               AND numero ~ '^[0-9]+$'
            """, con, tx);

        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@serie", serie);

        var proximo = Convert.ToInt64(await cmd.ExecuteScalarAsync());

        if (proximo > 999_999_999)
            throw new InvalidOperationException(
                $"A numeração do modelo {modelo}, série {serie} chegou ao limite. Use outra série.");

        return proximo.ToString();
    }

    // Confere a OS de origem com a linha da OS travada: precisa estar fechada (não cancelada),
    // ser do mesmo cliente e não ter outra nota ativa do mesmo tipo.
    private static async Task ValidarOsAsync(NpgsqlConnection con, NpgsqlTransaction tx, NotasSaidas nota)
    {
        string? situacaoOs;
        int? clienteOs;

        await using (var cmd = new NpgsqlCommand("""
            SELECT s.situacao_os, o.id_cliente
              FROM ordem_servicos o
              LEFT JOIN situacoes_os s ON s.id_situacao_os = o.id_situacao_os
             WHERE o.numero_os = @numeroOs
               FOR UPDATE OF o
            """, con, tx))
        {
            cmd.Parameters.AddWithValue("@numeroOs", nota.NumeroOs!.Value);

            await using var rd = await cmd.ExecuteReaderAsync();

            if (!await rd.ReadAsync())
                throw new InvalidOperationException($"Ordem de serviço {nota.NumeroOs} não encontrada.");

            situacaoOs = rd.IsDBNull(0) ? null : rd.GetString(0);
            clienteOs = rd.IsDBNull(1) ? null : rd.GetInt32(1);
        }

        if (!OrdemServicoRepository.SituacaoFaturavel(situacaoOs))
            throw new InvalidOperationException(
                $"A OS {nota.NumeroOs} está com situação {situacaoOs ?? "sem situação"}. Só OS fechada pode gerar nota.");

        if (clienteOs != nota.IdCliente)
            throw new InvalidOperationException(
                $"A nota precisa ser do mesmo cliente da OS {nota.NumeroOs}.");

        await using (var cmd = new NpgsqlCommand("""
            SELECT numero || '/' || serie
              FROM notas_saida
             WHERE numero_os = @numeroOs
               AND tipo_nota = @tipoNota
               AND situacao <> 'CANCELADA'
               AND NOT (numero = @numero AND modelo = @modelo AND serie = @serie AND id_cliente = @idCliente)
             LIMIT 1
            """, con, tx))
        {
            cmd.Parameters.AddWithValue("@numeroOs", nota.NumeroOs!.Value);
            cmd.Parameters.AddWithValue("@tipoNota", nota.TipoNota);
            AddKey(cmd, nota.Numero, nota.Modelo, nota.Serie, nota.IdCliente);

            if (await cmd.ExecuteScalarAsync() is string existente)
                throw new InvalidOperationException(nota.EhServico
                    ? $"A OS {nota.NumeroOs} já tem a nota de serviço {existente}."
                    : $"A OS {nota.NumeroOs} já tem a nota de saída {existente}.");
        }
    }

    private static void ValidarItens(NotasSaidas nota)
    {
        if (nota.TipoNota is not (TiposNotaSaida.Produto or TiposNotaSaida.Servico))
            throw new InvalidOperationException("Tipo de nota inválido.");

        if (nota.EhServico ? nota.Servicos.Count == 0 : nota.Produtos.Count == 0)
            throw new InvalidOperationException(nota.EhServico
                ? "Adicione ao menos um serviço."
                : "Adicione ao menos um produto.");
    }

    // Grava os itens conforme o tipo: produtos (nota de saída) ou serviços (nota de serviço).
    private static async Task InserirItensAsync(NpgsqlConnection con, NpgsqlTransaction tx, NotasSaidas nota)
    {
        if (nota.EhServico)
        {
            foreach (var servico in nota.Servicos)
                await InserirServicoAsync(con, tx, nota.Numero, nota.Modelo, nota.Serie, nota.IdCliente, servico);
        }
        else
        {
            foreach (var item in nota.Produtos)
                await InserirItemAsync(con, tx, nota.Numero, nota.Modelo, nota.Serie, nota.IdCliente, item);
        }
    }

    private static async Task InserirServicoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        string numero,
        string modelo,
        string serie,
        int idCliente,
        ServicosNotaSaida servico)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO servicos_nf_saida
                (numero, serie, modelo, id_cliente, id_servico, quantidade,
                 valor_unitario, desconto_percentual, desconto_valor, valor_total)
            VALUES
                (@numero, @serie, @modelo, @idCliente, @idServico, @quantidade,
                 @valorUnitario, @descontoPercentual, @descontoValor, @valorTotal)
            """, con, tx);

        AddKey(cmd, numero, modelo, serie, idCliente);
        cmd.Parameters.AddWithValue("@idServico", servico.IdServico);
        cmd.Parameters.AddWithValue("@quantidade", servico.Quantidade);
        cmd.Parameters.AddWithValue("@valorUnitario", servico.ValorUnitario);
        cmd.Parameters.AddWithValue("@descontoPercentual", servico.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", servico.DescontoValor);
        cmd.Parameters.AddWithValue("@valorTotal", servico.ValorTotal);

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirItemAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        string numero,
        string modelo,
        string serie,
        int idCliente,
        ProdutosNotaSaida item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO produtos_nf_saida
                (numero, serie, modelo, id_cliente, id_produto, quantidade,
                 valor_unitario, valor_total, rateio_frete, rateio_seguro,
                 rateio_outras, custo_final, desconto_percentual, desconto_valor)
            VALUES
                (@numero, @serie, @modelo, @idCliente, @idProduto, @quantidade,
                 @valorUnitario, @valorTotal, @rateioFrete, @rateioSeguro,
                 @rateioOutras, @custoFinal, @descontoPercentual, @descontoValor)
            """, con, tx);

        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@serie", serie);
        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@idCliente", idCliente);
        cmd.Parameters.AddWithValue("@idProduto", item.IdProduto);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@valorUnitario", item.ValorUnitario);
        cmd.Parameters.AddWithValue("@valorTotal", item.ValorTotal);
        cmd.Parameters.AddWithValue("@rateioFrete", item.RateioFrete);
        cmd.Parameters.AddWithValue("@rateioSeguro", item.RateioSeguro);
        cmd.Parameters.AddWithValue("@rateioOutras", item.RateioOutras);
        cmd.Parameters.AddWithValue("@custoFinal", item.CustoFinal);
        cmd.Parameters.AddWithValue("@descontoPercentual", item.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", item.DescontoValor);

        await cmd.ExecuteNonQueryAsync();
    }

    private static void AddParams(NpgsqlCommand cmd, NotasSaidas n)
    {
        cmd.Parameters.AddWithValue("@numero", n.Numero);
        cmd.Parameters.AddWithValue("@serie", n.Serie);
        cmd.Parameters.AddWithValue("@modelo", n.Modelo);
        cmd.Parameters.AddWithValue("@idCliente", n.IdCliente);
        cmd.Parameters.AddWithValue("@dataEmissao", n.DataEmissao);
        cmd.Parameters.AddWithValue("@dataSaida", (object?)n.DataSaida ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@tipoFrete", n.TipoFrete);
        cmd.Parameters.AddWithValue("@valorProdutos", n.ValorProdutos);
        cmd.Parameters.AddWithValue("@valorFrete", n.ValorFrete);
        cmd.Parameters.AddWithValue("@valorSeguro", n.ValorSeguro);
        cmd.Parameters.AddWithValue("@outrasDespesas", n.OutrasDespesas);
        cmd.Parameters.AddWithValue("@valorDesconto", n.ValorDesconto);
        cmd.Parameters.AddWithValue("@valorTotal", n.ValorTotal);
        cmd.Parameters.AddWithValue("@idCondicao", (object?)n.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idTransportador", (object?)n.IdTransportador ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@placaVeiculo", (object?)n.PlacaVeiculo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@observacoes", (object?)n.Observacoes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@situacao", n.Situacao);
        cmd.Parameters.AddWithValue("@tipoNota", n.TipoNota);
        cmd.Parameters.AddWithValue("@numeroOs", n.NumeroOs is > 0 ? n.NumeroOs.Value : DBNull.Value);
    }

    private static void AddKey(NpgsqlCommand cmd, string numero, string modelo, string serie, int idCliente)
    {
        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@serie", serie);
        cmd.Parameters.AddWithValue("@idCliente", idCliente);
    }

    private static NotasSaidas Map(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        return new NotasSaidas
        {
            Numero = rd.GetString(O("numero")),
            Serie = rd.GetString(O("serie")),
            Modelo = rd.GetString(O("modelo")),
            IdCliente = rd.GetInt32(O("id_cliente")),
            DataEmissao = rd.GetDateTime(O("data_emissao")),
            DataSaida = rd.IsDBNull(O("data_saida")) ? null : rd.GetDateTime(O("data_saida")),
            TipoFrete = rd.GetString(O("tipo_frete")),
            ValorProdutos = rd.GetDecimal(O("valor_produtos")),
            ValorFrete = rd.GetDecimal(O("valor_frete")),
            ValorSeguro = rd.GetDecimal(O("valor_seguro")),
            OutrasDespesas = rd.GetDecimal(O("outras_despesas")),
            ValorDesconto = rd.GetDecimal(O("valor_desconto")),
            ValorTotal = rd.GetDecimal(O("valor_total")),
            IdCondicaoPagamento = rd.IsDBNull(O("id_condicao_pagamento")) ? null : rd.GetInt32(O("id_condicao_pagamento")),
            IdTransportador = rd.IsDBNull(O("id_transportador")) ? null : rd.GetInt32(O("id_transportador")),
            PlacaVeiculo = rd.IsDBNull(O("placa_veiculo")) ? null : rd.GetString(O("placa_veiculo")),
            Observacoes = rd.IsDBNull(O("observacoes")) ? null : rd.GetString(O("observacoes")),
            Situacao = rd.IsDBNull(O("situacao")) ? "PENDENTE" : rd.GetString(O("situacao")),
            MotivoCancelamento = rd.IsDBNull(O("motivo_cancelamento")) ? null : rd.GetString(O("motivo_cancelamento")),
            TipoNota = rd.GetString(O("tipo_nota")),
            NumeroOs = rd.IsDBNull(O("numero_os")) ? null : rd.GetInt32(O("numero_os")),

            Cliente = rd.IsDBNull(O("cli_id")) ? null : new Clientes
            {
                IdCliente = rd.GetInt32(O("cli_id")),
                Cliente = rd.GetString(O("cli_nome")),
                Ativo = !rd.IsDBNull(O("cli_ativo")) && rd.GetBoolean(O("cli_ativo"))
            },

            CondicaoPagamento = rd.IsDBNull(O("cond_id")) ? null : new CondicaoPagamentos
            {
                IdCondicaoPagamento = rd.GetInt32(O("cond_id")),
                CondicaoPagamento = rd.IsDBNull(O("cond_nome")) ? "" : rd.GetString(O("cond_nome"))
            },

            Transportador = rd.IsDBNull(O("transp_id")) ? null : new Transportadores
            {
                IdTransportador = rd.GetInt32(O("transp_id")),
                Transportador = rd.IsDBNull(O("transp_nome")) ? null : rd.GetString(O("transp_nome")),
                Ativo = !rd.IsDBNull(O("transp_ativo")) && rd.GetBoolean(O("transp_ativo"))
            }
        };
    }

    private static ProdutosNotaSaida MapItem(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        return new ProdutosNotaSaida
        {
            Numero = rd.GetString(O("numero")),
            Modelo = rd.GetString(O("modelo")),
            Serie = rd.GetString(O("serie")),
            IdClinete = rd.GetInt32(O("id_cliente")),
            IdProduto = rd.GetInt32(O("id_produto")),
            Quantidade = rd.GetDecimal(O("quantidade")),
            ValorUnitario = rd.GetDecimal(O("valor_unitario")),
            ValorTotal = rd.GetDecimal(O("valor_total")),
            RateioFrete = rd.GetDecimal(O("rateio_frete")),
            RateioSeguro = rd.GetDecimal(O("rateio_seguro")),
            RateioOutras = rd.GetDecimal(O("rateio_outras")),
            CustoFinal = rd.GetDecimal(O("custo_final")),
            DescontoPercentual = rd.GetDecimal(O("desconto_percentual")),
            DescontoValor = rd.GetDecimal(O("desconto_valor")),

            Produto = rd.IsDBNull(O("prod_id")) ? null : new Produtos
            {
                IdProduto = rd.GetInt32(O("prod_id")),
                Produto = rd.GetString(O("prod_nome")),
                Unidade = rd.IsDBNull(O("prod_unidade")) ? "" : rd.GetString(O("prod_unidade")),
                Ativo = !rd.IsDBNull(O("prod_ativo")) && rd.GetBoolean(O("prod_ativo"))
            }
        };
    }

    private static ServicosNotaSaida MapServico(NpgsqlDataReader rd)
    {
        int O(string coluna) => rd.GetOrdinal(coluna);

        return new ServicosNotaSaida
        {
            Numero = rd.GetString(O("numero")),
            Modelo = rd.GetString(O("modelo")),
            Serie = rd.GetString(O("serie")),
            IdCliente = rd.GetInt32(O("id_cliente")),
            IdServico = rd.GetInt32(O("id_servico")),
            Quantidade = rd.GetDecimal(O("quantidade")),
            ValorUnitario = rd.GetDecimal(O("valor_unitario")),
            DescontoPercentual = rd.GetDecimal(O("desconto_percentual")),
            DescontoValor = rd.GetDecimal(O("desconto_valor")),
            ValorTotal = rd.GetDecimal(O("valor_total")),

            Servico = rd.IsDBNull(O("serv_nome")) ? null : new Servicos
            {
                IdServico = rd.GetInt32(O("id_servico")),
                Servico = rd.GetString(O("serv_nome")),
                Ativo = !rd.IsDBNull(O("serv_ativo")) && rd.GetBoolean(O("serv_ativo"))
            }
        };
    }
}
