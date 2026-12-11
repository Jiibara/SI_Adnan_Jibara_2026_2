using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public class NotaEntradaRepository(NpgsqlDataSource db, Banco banco)
{
    private const string SelectBase = """
        SELECT n.*,
               f.id_fornecedor          AS forn_id,
               f.fornecedor             AS forn_nome,
               f.ativo                  AS forn_ativo,
               cp.id_condicao_pagamento AS cond_id,
               cp.condicao_pagamento    AS cond_descricao,
               t.id_transportador       AS transp_id,
               t.transportador          AS transp_nome,
               t.ativo                  AS transp_ativo
          FROM notas_entrada n
          LEFT JOIN fornecedores f ON f.id_fornecedor = n.id_fornecedor
          LEFT JOIN condicoes_pagamentos cp ON cp.id_condicao_pagamento = n.id_condicao_pagamento
          LEFT JOIN transportadores t ON t.id_transportador = n.id_transportador
        """;

    private const string SelectItens = """
        SELECT pn.*,
               p.id_produto AS prod_id,
               p.produto    AS prod_nome,
               p.unidade    AS prod_unidade,
               p.ativo      AS prod_ativo
          FROM produtos_nf_entrada  pn
          LEFT JOIN produtos p ON p.id_produto = pn.id_produto
         WHERE pn.numero = @numero
           AND pn.modelo = @modelo
           AND pn.serie = @serie
           AND pn.id_fornecedor = @idFornecedor
        """;

    private const string SituacaoPendente = "PENDENTE";

    // ===================== Consultas =====================

    // desde: corta as notas emitidas antes dessa data (Utils/Periodo); PENDENTE aparece sempre. null = todas.
    public async Task<IEnumerable<NotasEntradas>> ListarAsync(DateTime? desde = null)
    {
        var lista = new List<NotasEntradas>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
             WHERE @desde IS NULL OR n.data_emissao >= @desde OR n.situacao = 'PENDENTE'
             ORDER BY n.numero, n.modelo, n.serie, n.id_fornecedor
            """);
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    // Página da lista (tela de notas de entrada): pesquisa em número, série, modelo, fornecedor, situação e
    // emissão; período pela emissão, com PENDENTE sempre; as mais recentes primeiro.
    public Task<ResultadoPaginado<NotasEntradas>> ListarPaginaAsync(ConsultaPaginada consulta) =>
        ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            """
            (@desde IS NULL OR n.data_emissao >= @desde OR n.situacao = 'PENDENTE')
            AND (@termo IS NULL OR concat_ws(' ', n.numero, n.serie, n.modelo, f.fornecedor, n.situacao,
                                             to_char(n.data_emissao, 'DD/MM/YYYY')) ILIKE @termo)
            """,
            "n.data_emissao DESC, n.numero DESC, n.modelo, n.serie, n.id_fornecedor",
            consulta,
            Mapear);

    public async Task<IEnumerable<NotasEntradas>> ListarPorFornecedorAsync(int idFornecedor)
    {
        var lista = new List<NotasEntradas>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
             WHERE n.id_fornecedor = @idFornecedor
             ORDER BY n.numero, n.modelo, n.serie
            """);

        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<NotasEntradas?> ObterAsync(string numero, string modelo, string serie, int idFornecedor)
    {
        NotasEntradas? nota;

        await using (var cmd = db.CreateCommand($"""
            {SelectBase}
             WHERE n.numero = @numero
               AND n.modelo = @modelo
               AND n.serie = @serie
               AND n.id_fornecedor = @idFornecedor
            """))
        {
            Chave(cmd, numero, modelo, serie, idFornecedor);

            await using var rd = await cmd.ExecuteReaderAsync();
            nota = await rd.ReadAsync() ? Mapear(rd) : null;
        }

        if (nota is null)
            return null;

        nota.Produtos = await ListarItensAsync(numero, modelo, serie, idFornecedor);
        return nota;
    }

    private async Task<List<ProdutosNotaEntrada>> ListarItensAsync(
        string numero, string modelo, string serie, int idFornecedor)
    {
        var lista = new List<ProdutosNotaEntrada>();

        await using var cmd = db.CreateCommand(SelectItens);
        Chave(cmd, numero, modelo, serie, idFornecedor);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearItem(rd));

        return lista;
    }

    // ===================== Inserir / Atualizar / Excluir =====================

    public async Task<NotasEntradas> InserirAsync(NotasEntradas n)
    {
        n.Situacao = SituacaoPendente;

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await ValidarPedidoAsync(con, tx, n);

            await using (var cmd = new NpgsqlCommand("""
                INSERT INTO notas_entrada
                    (numero, serie, modelo, id_fornecedor, data_emissao, data_chegada, tipo_frete,
                     valor_produtos, valor_frete, valor_seguro, outras_despesas, valor_desconto,
                     valor_total, id_condicao_pagamento, id_transportador, placa_veiculo,
                     observacoes, situacao, numero_compra, id_usuario_ultima_alteracao)
                VALUES
                    (@numero, @serie, @modelo, @idFornecedor, @dataEmissao, @dataChegada, @tipoFrete,
                     @valorProdutos, @valorFrete, @valorSeguro, @outrasDespesas, @valorDesconto,
                     @valorTotal, @idCondicaoPagamento, @idTransportador, @placaVeiculo,
                     @observacoes, @situacao, @numeroCompra, @idUsuario)
                """, con, tx))
            {
                Parametros(cmd, n);
                await cmd.ExecuteNonQueryAsync();
            }

            foreach (var item in n.Produtos)
                await InserirItemAsync(con, tx, n.Numero, n.Modelo, n.Serie, n.IdFornecedor, item);
        });

        return n;
    }

    // O pedido de compra importado precisa existir e ser do mesmo fornecedor da nota (RN206).
    private static async Task ValidarPedidoAsync(NpgsqlConnection con, NpgsqlTransaction tx, NotasEntradas n)
    {
        if (n.NumeroCompra <= 0)
            return;

        await using var cmd = new NpgsqlCommand(
            "SELECT id_fornecedor FROM compras WHERE numero_compra = @numeroCompra", con, tx);
        cmd.Parameters.AddWithValue("@numeroCompra", n.NumeroCompra);

        var fornecedor = await cmd.ExecuteScalarAsync();

        if (fornecedor is null or DBNull)
            throw new InvalidOperationException("Pedido de compra não encontrado.");

        if (Convert.ToInt32(fornecedor) != n.IdFornecedor)
            throw new InvalidOperationException(
                "O pedido selecionado pertence a outro fornecedor. Selecione um pedido do fornecedor atual.");
    }

    public async Task AtualizarAsync(NotasEntradas n)
    {
        n.Situacao = SituacaoPendente;

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var situacao = await TravarSituacaoAsync(con, tx, n.Numero, n.Modelo, n.Serie, n.IdFornecedor);

            if (!situacao.Equals(SituacaoPendente, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota está com situação {situacao} e não pode mais ser editada.");

            await ValidarPedidoAsync(con, tx, n);

            await using (var cmd = new NpgsqlCommand("""
                UPDATE notas_entrada
                   SET data_emissao = @dataEmissao,
                       data_chegada = @dataChegada,
                       tipo_frete = @tipoFrete,
                       valor_produtos = @valorProdutos,
                       valor_frete = @valorFrete,
                       valor_seguro = @valorSeguro,
                       outras_despesas = @outrasDespesas,
                       valor_desconto = @valorDesconto,
                       valor_total = @valorTotal,
                       id_condicao_pagamento = @idCondicaoPagamento,
                       id_transportador = @idTransportador,
                       placa_veiculo = @placaVeiculo,
                       observacoes = @observacoes,
                       situacao = @situacao,
                       numero_compra = @numeroCompra,
                       data_ultima_alteracao = CURRENT_TIMESTAMP,
                       id_usuario_ultima_alteracao = @idUsuario
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_fornecedor = @idFornecedor
                """, con, tx))
            {
                Parametros(cmd, n);
                await cmd.ExecuteNonQueryAsync();
            }

            await ExcluirItensAsync(con, tx, n.Numero, n.Modelo, n.Serie, n.IdFornecedor);

            foreach (var item in n.Produtos)
                await InserirItemAsync(con, tx, n.Numero, n.Modelo, n.Serie, n.IdFornecedor, item);
        });
    }

    public async Task ExcluirAsync(string numero, string modelo, string serie, int idFornecedor)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            var situacao = await TravarSituacaoAsync(con, tx, numero, modelo, serie, idFornecedor);

            if (!situacao.Equals(SituacaoPendente, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota está com situação {situacao} e não pode ser excluída.");

            await ExcluirItensAsync(con, tx, numero, modelo, serie, idFornecedor);

            await using var cmd = new NpgsqlCommand("""
                DELETE FROM notas_entrada
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_fornecedor = @idFornecedor
                """, con, tx);

            Chave(cmd, numero, modelo, serie, idFornecedor);
            await cmd.ExecuteNonQueryAsync();
        });
    }

    // ===================== Confirmar / Cancelar =====================

    // Confere a nota: dá entrada no estoque/custo médio e gera as contas a pagar.
    public async Task ConfirmarAsync(string numero, string modelo, string serie, int idFornecedor)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            string situacao;
            int? idCondicaoPagamento;
            decimal valorTotal;
            DateTime dataEmissao;

            // Trava a linha e já lê os dados necessários
            await using (var cmd = new NpgsqlCommand("""
                SELECT situacao, id_condicao_pagamento, valor_total, data_emissao
                  FROM notas_entrada
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_fornecedor = @idFornecedor
                   FOR UPDATE
                """, con, tx))
            {
                Chave(cmd, numero, modelo, serie, idFornecedor);

                await using var rd = await cmd.ExecuteReaderAsync();

                if (!await rd.ReadAsync())
                    throw new InvalidOperationException("Nota de entrada não encontrada.");

                var iSituacao = rd.GetOrdinal("situacao");
                var iCondicao = rd.GetOrdinal("id_condicao_pagamento");

                situacao = rd.IsDBNull(iSituacao) ? "" : rd.GetString(iSituacao);
                idCondicaoPagamento = rd.IsDBNull(iCondicao) ? null : rd.GetInt32(iCondicao);
                valorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total"));
                dataEmissao = rd.GetDateTime(rd.GetOrdinal("data_emissao"));
            }

            if (!situacao.Equals(SituacaoPendente, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"A nota não pode ser confirmada porque está com situação {situacao}.");

            var itens = new List<ProdutosNotaEntrada>();

            await using (var cmd = new NpgsqlCommand(SelectItens, con, tx))
            {
                Chave(cmd, numero, modelo, serie, idFornecedor);

                await using var rd = await cmd.ExecuteReaderAsync();

                while (await rd.ReadAsync())
                    itens.Add(MapearItem(rd));
            }

            if (itens.Count == 0)
                throw new InvalidOperationException(
                    "A nota não pode ser confirmada porque não possui produtos.");

            foreach (var item in itens)
            {
                if (item.Quantidade <= 0)
                    throw new InvalidOperationException(
                        $"A quantidade do produto {item.IdProduto} deve ser maior que zero.");

                var custoUnitario = item.CustoFinal > 0 ? item.CustoFinal : item.ValorUnitario;

                if (custoUnitario <= 0)
                    throw new InvalidOperationException(
                        $"O custo do produto {item.IdProduto} deve ser maior que zero.");

                await MovimentoEstoqueRepository.RegistrarEntradaAsync(
                    con, tx, numero, modelo, serie, idFornecedor,
                    item.IdProduto, item.Quantidade, custoUnitario,
                    $"Entrada da Nota {numero}/{serie} - Fornecedor {idFornecedor}");
            }

            await ContaPagarRepository.GerarContasDaNotaAsync(
                con, tx, numero, modelo, serie, idFornecedor,
                idCondicaoPagamento, valorTotal, dataEmissao);

            await using (var cmd = new NpgsqlCommand("""
                UPDATE notas_entrada
                   SET situacao = 'CONFERIDA',
                       data_chegada = COALESCE(data_chegada, CURRENT_DATE),
                       data_ultima_alteracao = CURRENT_TIMESTAMP
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_fornecedor = @idFornecedor
                   AND situacao = 'PENDENTE'
                """, con, tx))
            {
                Chave(cmd, numero, modelo, serie, idFornecedor);

                if (await cmd.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("Não foi possível confirmar a nota de entrada.");
            }
        });
    }

    // Cancela a nota desfazendo seus efeitos, tudo na mesma transação:
    //  - CONFERIDA: cancela contas a pagar (bloqueia se houver paga) e restaura estoque/custo médio
    public async Task CancelarAsync(string numero, string modelo, string serie, int idFornecedor, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("O motivo do cancelamento é obrigatório.");

        // A coluna motivo_cancelamento é varchar(150)
        motivo = motivo.Trim();

        if (motivo.Length > 150)
            throw new InvalidOperationException("O motivo do cancelamento deve ter no máximo 150 caracteres.");

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var situacao = await TravarSituacaoAsync(con, tx, numero, modelo, serie, idFornecedor);

            if (situacao.Equals("CANCELADA", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("A nota de entrada já está cancelada.");

            if (situacao.Equals("CONFERIDA", StringComparison.OrdinalIgnoreCase))
            {
                await ContaPagarRepository.CancelarContasDaNotaAsync(
                    con, tx, numero, modelo, serie, idFornecedor);

                await MovimentoEstoqueRepository.RemoverEntradaAsync(
                    con, tx, numero, modelo, serie, idFornecedor);
            }

            await using var cmd = new NpgsqlCommand("""
                UPDATE notas_entrada
                   SET situacao = 'CANCELADA',
                       motivo_cancelamento = @motivo,
                       data_ultima_alteracao = CURRENT_TIMESTAMP
                 WHERE numero = @numero
                   AND modelo = @modelo
                   AND serie = @serie
                   AND id_fornecedor = @idFornecedor
                   AND situacao = @situacaoAtual
                """, con, tx);

            Chave(cmd, numero, modelo, serie, idFornecedor);
            cmd.Parameters.AddWithValue("@motivo", motivo);
            cmd.Parameters.AddWithValue("@situacaoAtual", situacao);

            if (await cmd.ExecuteNonQueryAsync() != 1)
                throw new InvalidOperationException(
                    $"Não foi possível cancelar a nota de entrada. Situação atual: {situacao}.");
        });
    }

    // ===================== Auxiliares =====================

    // Trava a linha da nota e devolve a situação atual.
    private static async Task<string> TravarSituacaoAsync(
        NpgsqlConnection con, NpgsqlTransaction tx,
        string numero, string modelo, string serie, int idFornecedor)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT situacao
              FROM notas_entrada
             WHERE numero = @numero
               AND modelo = @modelo
               AND serie = @serie
               AND id_fornecedor = @idFornecedor
               FOR UPDATE
            """, con, tx);

        Chave(cmd, numero, modelo, serie, idFornecedor);

        return (await cmd.ExecuteScalarAsync())?.ToString()
            ?? throw new InvalidOperationException("Nota de entrada não encontrada.");
    }

    private static async Task ExcluirItensAsync(
        NpgsqlConnection con, NpgsqlTransaction tx,
        string numero, string modelo, string serie, int idFornecedor)
    {
        await using var cmd = new NpgsqlCommand("""
            DELETE FROM produtos_nf_entrada 
             WHERE numero = @numero
               AND modelo = @modelo
               AND serie = @serie
               AND id_fornecedor = @idFornecedor
            """, con, tx);

        Chave(cmd, numero, modelo, serie, idFornecedor);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirItemAsync(
        NpgsqlConnection con, NpgsqlTransaction tx,
        string numero, string modelo, string serie, int idFornecedor, ProdutosNotaEntrada item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO produtos_nf_entrada 
                (numero, modelo, serie, id_fornecedor, id_produto, quantidade, valor_unitario, valor_total,
                 desconto_percentual, desconto_valor, rateio_frete, rateio_seguro, rateio_outras, custo_final)
            VALUES
                (@numero, @modelo, @serie, @idFornecedor, @idProduto, @quantidade, @valorUnitario, @valorTotal,
                 @descontoPercentual, @descontoValor, @rateioFrete, @rateioSeguro, @rateioOutras, @custoFinal)
            """, con, tx);

        Chave(cmd, numero, modelo, serie, idFornecedor);
        cmd.Parameters.AddWithValue("@idProduto", item.IdProduto);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@valorUnitario", item.ValorUnitario);
        cmd.Parameters.AddWithValue("@valorTotal", item.ValorTotal);
        cmd.Parameters.AddWithValue("@descontoPercentual", item.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", item.DescontoValor);
        cmd.Parameters.AddWithValue("@rateioFrete", item.RateioFrete);
        cmd.Parameters.AddWithValue("@rateioSeguro", item.RateioSeguro);
        cmd.Parameters.AddWithValue("@rateioOutras", item.RateioOutras);
        cmd.Parameters.AddWithValue("@custoFinal", item.CustoFinal);

        await cmd.ExecuteNonQueryAsync();
    }

    private static void Chave(NpgsqlCommand cmd, string numero, string modelo, string serie, int idFornecedor)
    {
        cmd.Parameters.AddWithValue("@numero", numero);
        cmd.Parameters.AddWithValue("@modelo", modelo);
        cmd.Parameters.AddWithValue("@serie", serie);
        cmd.Parameters.AddWithValue("@idFornecedor", idFornecedor);
    }

    private static void Parametros(NpgsqlCommand cmd, NotasEntradas n)
    {
        Chave(cmd, n.Numero, n.Modelo, n.Serie, n.IdFornecedor);
        cmd.Parameters.AddWithValue("@dataEmissao", n.DataEmissao.Date);
        cmd.Parameters.AddWithValue("@dataChegada", (object?)n.DataChegada?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@tipoFrete", n.TipoFrete);
        cmd.Parameters.AddWithValue("@valorProdutos", n.ValorProdutos);
        cmd.Parameters.AddWithValue("@valorFrete", n.ValorFrete);
        cmd.Parameters.AddWithValue("@valorSeguro", n.ValorSeguro);
        cmd.Parameters.AddWithValue("@outrasDespesas", n.OutrasDespesas);
        cmd.Parameters.AddWithValue("@valorDesconto", n.ValorDesconto);
        cmd.Parameters.AddWithValue("@valorTotal", n.ValorTotal);
        cmd.Parameters.AddWithValue("@idCondicaoPagamento", (object?)n.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idTransportador", (object?)n.IdTransportador ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@placaVeiculo", (object?)n.PlacaVeiculo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@observacoes", (object?)n.Observacoes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@situacao", n.Situacao);
        cmd.Parameters.AddWithValue("@numeroCompra", n.NumeroCompra > 0 ? n.NumeroCompra : DBNull.Value);
        cmd.Parameters.AddWithValue("@idUsuario", (object?)n.IdUsuarioUltimaAlteracao ?? DBNull.Value);
    }

    // ===================== Mapeamento =====================

    private static NotasEntradas Mapear(NpgsqlDataReader rd) => new()
    {
        Numero = rd.GetString(rd.GetOrdinal("numero")),
        Serie = rd.GetString(rd.GetOrdinal("serie")),
        Modelo = rd.GetString(rd.GetOrdinal("modelo")),
        IdFornecedor = rd.GetInt32(rd.GetOrdinal("id_fornecedor")),
        DataEmissao = rd.GetDateTime(rd.GetOrdinal("data_emissao")),
        DataChegada = rd.IsDBNull(rd.GetOrdinal("data_chegada")) ? null : rd.GetDateTime(rd.GetOrdinal("data_chegada")),
        TipoFrete = rd.GetString(rd.GetOrdinal("tipo_frete")).Trim(),
        ValorProdutos = rd.GetDecimal(rd.GetOrdinal("valor_produtos")),
        ValorFrete = rd.GetDecimal(rd.GetOrdinal("valor_frete")),
        ValorSeguro = rd.GetDecimal(rd.GetOrdinal("valor_seguro")),
        OutrasDespesas = rd.GetDecimal(rd.GetOrdinal("outras_despesas")),
        ValorDesconto = rd.GetDecimal(rd.GetOrdinal("valor_desconto")),
        ValorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total")),
        IdCondicaoPagamento = rd.IsDBNull(rd.GetOrdinal("id_condicao_pagamento")) ? null : rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
        IdTransportador = rd.IsDBNull(rd.GetOrdinal("id_transportador")) ? null : rd.GetInt32(rd.GetOrdinal("id_transportador")),
        PlacaVeiculo = rd.IsDBNull(rd.GetOrdinal("placa_veiculo")) ? null : rd.GetString(rd.GetOrdinal("placa_veiculo")),
        Observacoes = rd.IsDBNull(rd.GetOrdinal("observacoes")) ? null : rd.GetString(rd.GetOrdinal("observacoes")),
        Situacao = rd.IsDBNull(rd.GetOrdinal("situacao")) ? SituacaoPendente : rd.GetString(rd.GetOrdinal("situacao")),
        NumeroCompra = rd.IsDBNull(rd.GetOrdinal("numero_compra")) ? 0 : rd.GetInt32(rd.GetOrdinal("numero_compra")),
        MotivoCancelamento = rd.IsDBNull(rd.GetOrdinal("motivo_cancelamento")) ? null : rd.GetString(rd.GetOrdinal("motivo_cancelamento")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),

        Fornecedor = rd.IsDBNull(rd.GetOrdinal("forn_nome")) ? null : new Fornecedores
        {
            IdFornecedor = rd.GetInt32(rd.GetOrdinal("forn_id")),
            Fornecedor = rd.GetString(rd.GetOrdinal("forn_nome")),
            Ativo = !rd.IsDBNull(rd.GetOrdinal("forn_ativo")) && rd.GetBoolean(rd.GetOrdinal("forn_ativo"))
        },

        CondicaoPagamento = rd.IsDBNull(rd.GetOrdinal("cond_descricao")) ? null : new CondicaoPagamentos
        {
            IdCondicaoPagamento = rd.GetInt32(rd.GetOrdinal("cond_id")),
            CondicaoPagamento = rd.GetString(rd.GetOrdinal("cond_descricao"))
        },

        Transportador = rd.IsDBNull(rd.GetOrdinal("transp_nome")) ? null : new Transportadores
        {
            IdTransportador = rd.GetInt32(rd.GetOrdinal("transp_id")),
            Transportador = rd.GetString(rd.GetOrdinal("transp_nome")),
            Ativo = !rd.IsDBNull(rd.GetOrdinal("transp_ativo")) && rd.GetBoolean(rd.GetOrdinal("transp_ativo"))
        }
    };

    private static ProdutosNotaEntrada MapearItem(NpgsqlDataReader rd) => new()
    {
        Numero = rd.GetString(rd.GetOrdinal("numero")),
        Modelo = rd.GetString(rd.GetOrdinal("modelo")),
        Serie = rd.GetString(rd.GetOrdinal("serie")),
        IdFornecedor = rd.GetInt32(rd.GetOrdinal("id_fornecedor")),
        IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
        Quantidade = rd.GetInt32(rd.GetOrdinal("quantidade")),
        ValorUnitario = rd.GetDecimal(rd.GetOrdinal("valor_unitario")),
        ValorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total")),
        DescontoPercentual = rd.IsDBNull(rd.GetOrdinal("desconto_percentual")) ? 0 : rd.GetDecimal(rd.GetOrdinal("desconto_percentual")),
        DescontoValor = rd.IsDBNull(rd.GetOrdinal("desconto_valor")) ? 0 : rd.GetDecimal(rd.GetOrdinal("desconto_valor")),
        RateioFrete = rd.IsDBNull(rd.GetOrdinal("rateio_frete")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_frete")),
        RateioSeguro = rd.IsDBNull(rd.GetOrdinal("rateio_seguro")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_seguro")),
        RateioOutras = rd.IsDBNull(rd.GetOrdinal("rateio_outras")) ? 0 : rd.GetDecimal(rd.GetOrdinal("rateio_outras")),
        CustoFinal = rd.IsDBNull(rd.GetOrdinal("custo_final")) ? 0 : rd.GetDecimal(rd.GetOrdinal("custo_final")),

        Produto = rd.IsDBNull(rd.GetOrdinal("prod_nome")) ? null : new Produtos
        {
            IdProduto = rd.GetInt32(rd.GetOrdinal("prod_id")),
            Produto = rd.GetString(rd.GetOrdinal("prod_nome")),
            Unidade = rd.IsDBNull(rd.GetOrdinal("prod_unidade")) ? "" : rd.GetString(rd.GetOrdinal("prod_unidade")),
            Ativo = !rd.IsDBNull(rd.GetOrdinal("prod_ativo")) && rd.GetBoolean(rd.GetOrdinal("prod_ativo"))
        }
    };
}