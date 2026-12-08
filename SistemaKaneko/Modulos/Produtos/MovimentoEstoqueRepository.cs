using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data
{
    public class MovimentoEstoqueRepository(NpgsqlDataSource db)
    {
        private const string SelectBase = @"
            SELECT m.*,
                   p.id_produto AS prod_id,
                   p.produto AS prod_nome,
                   p.unidade AS prod_unidade,
                   p.ativo AS prod_ativo
            FROM movimento_estoque m
            LEFT JOIN produtos p ON p.id_produto = m.id_produto";

        public async Task<IEnumerable<MovimentosEstoque>> ListarAsync()
        {
            var list = new List<MovimentosEstoque>();

            await using var cmd = db.CreateCommand(
                $"{SelectBase} ORDER BY m.data_movimento DESC, m.id_produto");

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                list.Add(Map(rd));

            return list;
        }

        public async Task<IEnumerable<MovimentosEstoque>> ListarPorProdutoAsync(int idProduto)
        {
            var list = new List<MovimentosEstoque>();

            await using var cmd = db.CreateCommand(
                $"{SelectBase} WHERE m.id_produto = @idProduto ORDER BY m.data_movimento, m.numero, m.modelo, m.serie");

            cmd.Parameters.AddWithValue("@idProduto", idProduto);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                list.Add(Map(rd));

            return list;
        }

        public Task<IEnumerable<MovimentosEstoque>> ListarPorNotaEntradaAsync(
            string numero, string modelo, string serie, int idFornecedor) =>
            ListarPorNotaAsync("ENTRADA", numero, modelo, serie, idFornecedor);

        public Task<IEnumerable<MovimentosEstoque>> ListarPorNotaSaidaAsync(
            string numero, string modelo, string serie, int idCliente) =>
            ListarPorNotaAsync("SAIDA", numero, modelo, serie, idCliente);

        private async Task<IEnumerable<MovimentosEstoque>> ListarPorNotaAsync(
            string tipo, string numero, string modelo, string serie, int idParceiro)
        {
            var list = new List<MovimentosEstoque>();

            await using var cmd = db.CreateCommand($@"
                {SelectBase}
                WHERE m.tipo = @tipo
                  AND m.numero = @numero
                  AND m.modelo = @modelo
                  AND m.serie = @serie
                  AND m.id_parceiro = @idParceiro
                ORDER BY m.id_produto");

            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@numero", numero);
            cmd.Parameters.AddWithValue("@modelo", modelo);
            cmd.Parameters.AddWithValue("@serie", serie);
            cmd.Parameters.AddWithValue("@idParceiro", idParceiro);

            await using var rd = await cmd.ExecuteReaderAsync();

            while (await rd.ReadAsync())
                list.Add(Map(rd));

            return list;
        }

        public static async Task RegistrarEntradaAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string numero, string modelo, string serie, int idFornecedor,
            int idProduto, decimal quantidade, decimal custoUnitario, string? observacao = null)
        {
            if (quantidade <= 0)
                throw new InvalidOperationException(
                    $"A quantidade do produto {idProduto} deve ser maior que zero.");

            if (custoUnitario <= 0)
                throw new InvalidOperationException(
                    $"O custo do produto {idProduto} deve ser maior que zero.");

            var (saldoAnterior, custoMedioAnterior) =
                await BloquearProdutoAsync(con, tx, idProduto);

            var saldoPosterior = saldoAnterior + quantidade;

            var custoMedioPosterior = saldoAnterior <= 0
                ? custoUnitario
                : Math.Round(
                    (saldoAnterior * custoMedioAnterior + quantidade * custoUnitario) / saldoPosterior,
                    4,
                    MidpointRounding.AwayFromZero);

            var mov = new MovimentosEstoque
            {
                Tipo = "ENTRADA",
                Numero = numero,
                Modelo = modelo,
                Serie = serie,
                IdParceiro = idFornecedor,
                IdProduto = idProduto,
                Quantidade = quantidade,
                CustoUnitario = custoUnitario,
                ValorTotal = Math.Round(quantidade * custoUnitario, 2, MidpointRounding.AwayFromZero),
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                CustoMedioAnterior = custoMedioAnterior,
                CustoMedioPosterior = custoMedioPosterior,
                Observacao = observacao
            };

            await InserirAsync(con, tx, "movimentos_estoque_entrada", "id_fornecedor", mov);
            await AtualizarProdutoAsync(con, tx, idProduto, saldoPosterior, custoMedioPosterior);
        }

        public static async Task RegistrarSaidaAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string numero, string modelo, string serie, int idCliente,
            int idProduto, decimal quantidade, string? observacao = null)
        {
            if (quantidade <= 0)
                throw new InvalidOperationException(
                    $"A quantidade do produto {idProduto} deve ser maior que zero.");

            var (saldoAnterior, custoMedioAnterior) =
                await BloquearProdutoAsync(con, tx, idProduto);

            if (quantidade > saldoAnterior)
                throw new InvalidOperationException(
                    $"Saldo insuficiente do produto {idProduto}: disponível {saldoAnterior}, solicitado {quantidade}.");

            var saldoPosterior = saldoAnterior - quantidade;

            var mov = new MovimentosEstoque
            {
                Tipo = "SAIDA",
                Numero = numero,
                Modelo = modelo,
                Serie = serie,
                IdParceiro = idCliente,
                IdProduto = idProduto,
                Quantidade = quantidade,
                CustoUnitario = custoMedioAnterior,
                ValorTotal = Math.Round(quantidade * custoMedioAnterior, 2, MidpointRounding.AwayFromZero),
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                CustoMedioAnterior = custoMedioAnterior,
                CustoMedioPosterior = custoMedioAnterior,
                Observacao = observacao
            };

            await InserirAsync(con, tx, "movimentos_estoque_saida", "id_cliente", mov);
            await AtualizarProdutoAsync(con, tx, idProduto, saldoPosterior, custoMedioAnterior);
        }

        public static Task RemoverEntradaAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string numero, string modelo, string serie, int idFornecedor) =>
            DesfazerAsync(con, tx, "movimentos_estoque_entrada", "id_fornecedor",
                "ENTRADA", numero, modelo, serie, idFornecedor);

        public static Task RemoverSaidaAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string numero, string modelo, string serie, int idCliente) =>
            DesfazerAsync(con, tx, "movimentos_estoque_saida", "id_cliente",
                "SAIDA", numero, modelo, serie, idCliente);

        private static async Task<(decimal Saldo, decimal CustoMedio)> BloquearProdutoAsync(
            NpgsqlConnection con, NpgsqlTransaction tx, int idProduto)
        {
            await using var cmd = new NpgsqlCommand(@"
                SELECT saldo, custo_medio
                FROM produtos
                WHERE id_produto = @idProduto
                FOR UPDATE", con, tx);

            cmd.Parameters.AddWithValue("@idProduto", idProduto);

            await using var rd = await cmd.ExecuteReaderAsync();

            if (!await rd.ReadAsync())
                throw new InvalidOperationException($"Produto {idProduto} não encontrado.");

            var ordSaldo = rd.GetOrdinal("saldo");
            var ordCustoMedio = rd.GetOrdinal("custo_medio");

            return (
                rd.IsDBNull(ordSaldo) ? 0m : rd.GetDecimal(ordSaldo),
                rd.IsDBNull(ordCustoMedio) ? 0m : rd.GetDecimal(ordCustoMedio));
        }

        private static async Task AtualizarProdutoAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            int idProduto, decimal saldo, decimal custoMedio)
        {
            await using var cmd = new NpgsqlCommand(@"
                UPDATE produtos
                SET saldo = @saldo,
                    custo_medio = @custoMedio
                WHERE id_produto = @idProduto", con, tx);

            cmd.Parameters.AddWithValue("@saldo", saldo);
            cmd.Parameters.AddWithValue("@custoMedio", custoMedio);
            cmd.Parameters.AddWithValue("@idProduto", idProduto);

            await cmd.ExecuteNonQueryAsync();
        }

        private static async Task InserirAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string tabela, string colParceiro, MovimentosEstoque m)
        {
            await using var cmd = new NpgsqlCommand($@"
                INSERT INTO {tabela}
                    (numero, modelo, serie, {colParceiro}, id_produto,
                     quantidade, custo_unitario, valor_total,
                     saldo_anterior, saldo_posterior,
                     custo_medio_anterior, custo_medio_posterior, observacao)
                VALUES
                    (@numero, @modelo, @serie, @idParceiro, @idProduto,
                     @quantidade, @custoUnitario, @valorTotal,
                     @saldoAnterior, @saldoPosterior,
                     @custoMedioAnterior, @custoMedioPosterior, @observacao)",
                con, tx);

            cmd.Parameters.AddWithValue("@numero", m.Numero);
            cmd.Parameters.AddWithValue("@modelo", m.Modelo);
            cmd.Parameters.AddWithValue("@serie", m.Serie);
            cmd.Parameters.AddWithValue("@idParceiro", m.IdParceiro);
            cmd.Parameters.AddWithValue("@idProduto", m.IdProduto);
            cmd.Parameters.AddWithValue("@quantidade", m.Quantidade);
            cmd.Parameters.AddWithValue("@custoUnitario", m.CustoUnitario);
            cmd.Parameters.AddWithValue("@valorTotal", m.ValorTotal);
            cmd.Parameters.AddWithValue("@saldoAnterior", m.SaldoAnterior);
            cmd.Parameters.AddWithValue("@saldoPosterior", m.SaldoPosterior);
            cmd.Parameters.AddWithValue("@custoMedioAnterior", m.CustoMedioAnterior);
            cmd.Parameters.AddWithValue("@custoMedioPosterior", m.CustoMedioPosterior);
            cmd.Parameters.AddWithValue("@observacao", (object?)m.Observacao ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }

        private static async Task DesfazerAsync(
            NpgsqlConnection con, NpgsqlTransaction tx,
            string tabela, string colParceiro, string tipo,
            string numero, string modelo, string serie, int idParceiro)
        {
            var movimentos =
                new List<(int IdProduto, DateTime Data, decimal SaldoAnterior, decimal CustoMedioAnterior)>();

            await using (var cmd = new NpgsqlCommand($@"
                SELECT id_produto, data_movimento, saldo_anterior, custo_medio_anterior
                FROM {tabela}
                WHERE numero = @numero
                  AND modelo = @modelo
                  AND serie = @serie
                  AND {colParceiro} = @idParceiro
                ORDER BY id_produto", con, tx))
            {
                cmd.Parameters.AddWithValue("@numero", numero);
                cmd.Parameters.AddWithValue("@modelo", modelo);
                cmd.Parameters.AddWithValue("@serie", serie);
                cmd.Parameters.AddWithValue("@idParceiro", idParceiro);

                await using var rd = await cmd.ExecuteReaderAsync();

                var ordProduto = rd.GetOrdinal("id_produto");
                var ordData = rd.GetOrdinal("data_movimento");
                var ordSaldo = rd.GetOrdinal("saldo_anterior");
                var ordCusto = rd.GetOrdinal("custo_medio_anterior");

                while (await rd.ReadAsync())
                {
                    movimentos.Add((
                        rd.GetInt32(ordProduto),
                        rd.GetDateTime(ordData),
                        rd.GetDecimal(ordSaldo),
                        rd.GetDecimal(ordCusto)));
                }
            }

            foreach (var mov in movimentos)
            {
                await BloquearProdutoAsync(con, tx, mov.IdProduto);

                await using (var chk = new NpgsqlCommand(@"
                    SELECT EXISTS (
                        SELECT 1
                        FROM movimento_estoque
                        WHERE id_produto = @idProduto
                          AND data_movimento >= @data
                          AND NOT (
                              tipo = @tipo
                              AND numero = @numero
                              AND modelo = @modelo
                              AND serie = @serie
                              AND id_parceiro = @idParceiro
                          )
                    )", con, tx))
                {
                    chk.Parameters.AddWithValue("@idProduto", mov.IdProduto);
                    chk.Parameters.AddWithValue("@data", mov.Data);
                    chk.Parameters.AddWithValue("@tipo", tipo);
                    chk.Parameters.AddWithValue("@numero", numero);
                    chk.Parameters.AddWithValue("@modelo", modelo);
                    chk.Parameters.AddWithValue("@serie", serie);
                    chk.Parameters.AddWithValue("@idParceiro", idParceiro);

                    if (Convert.ToBoolean(await chk.ExecuteScalarAsync()))
                        throw new InvalidOperationException(
                            $"Não é possível desfazer o estoque do produto {mov.IdProduto}: " +
                            "há movimentações posteriores ou com a mesma data. Utilize uma nota de devolução.");
                }

                await AtualizarProdutoAsync(
                    con, tx, mov.IdProduto, mov.SaldoAnterior, mov.CustoMedioAnterior);

                await using var del = new NpgsqlCommand($@"
                    DELETE FROM {tabela}
                    WHERE numero = @numero
                      AND modelo = @modelo
                      AND serie = @serie
                      AND {colParceiro} = @idParceiro
                      AND id_produto = @idProduto", con, tx);

                del.Parameters.AddWithValue("@numero", numero);
                del.Parameters.AddWithValue("@modelo", modelo);
                del.Parameters.AddWithValue("@serie", serie);
                del.Parameters.AddWithValue("@idParceiro", idParceiro);
                del.Parameters.AddWithValue("@idProduto", mov.IdProduto);

                await del.ExecuteNonQueryAsync();
            }
        }

        static MovimentosEstoque Map(NpgsqlDataReader rd) => new()
        {
            Tipo = rd.GetString(rd.GetOrdinal("tipo")),
            Numero = rd.GetString(rd.GetOrdinal("numero")),
            Modelo = rd.GetString(rd.GetOrdinal("modelo")),
            Serie = rd.GetString(rd.GetOrdinal("serie")),
            IdParceiro = rd.GetInt32(rd.GetOrdinal("id_parceiro")),
            IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
            Quantidade = rd.GetDecimal(rd.GetOrdinal("quantidade")),
            CustoUnitario = rd.GetDecimal(rd.GetOrdinal("custo_unitario")),
            ValorTotal = rd.GetDecimal(rd.GetOrdinal("valor_total")),
            SaldoAnterior = rd.GetDecimal(rd.GetOrdinal("saldo_anterior")),
            SaldoPosterior = rd.GetDecimal(rd.GetOrdinal("saldo_posterior")),
            CustoMedioAnterior = rd.GetDecimal(rd.GetOrdinal("custo_medio_anterior")),
            CustoMedioPosterior = rd.GetDecimal(rd.GetOrdinal("custo_medio_posterior")),
            DataMovimento = rd.GetDateTime(rd.GetOrdinal("data_movimento")),
            Observacao = rd.IsDBNull(rd.GetOrdinal("observacao"))
                ? null
                : rd.GetString(rd.GetOrdinal("observacao")),
            Produto = rd.IsDBNull(rd.GetOrdinal("prod_nome"))
                ? null
                : new Produtos
                {
                    IdProduto = rd.GetInt32(rd.GetOrdinal("prod_id")),
                    Produto = rd.GetString(rd.GetOrdinal("prod_nome")),
                    Unidade = rd.GetString(rd.GetOrdinal("prod_unidade")),
                    Ativo = !rd.IsDBNull(rd.GetOrdinal("prod_ativo"))
                        && rd.GetBoolean(rd.GetOrdinal("prod_ativo"))
                }
        };
    }
}
