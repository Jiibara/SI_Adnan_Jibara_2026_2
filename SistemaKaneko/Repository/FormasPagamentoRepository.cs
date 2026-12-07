using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class FormasPagamentoRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_forma_pagamento, forma_pagamento, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<FormasPagamento>> ListarAsync()
    {
        var lista = new List<FormasPagamento>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM formas_pagamentos ORDER BY id_forma_pagamento ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<FormasPagamento?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM formas_pagamentos WHERE id_forma_pagamento = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<FormasPagamento> InserirAsync(FormasPagamento f)
    {
        f.IdFormaPagamento = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO formas_pagamentos (forma_pagamento, ativo)
            VALUES (@forma_pagamento, @ativo)
            RETURNING id_forma_pagamento;
            """, con, tx);
            Parametros(cmd, f);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return f;
    }

    public async Task AtualizarAsync(FormasPagamento f)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE formas_pagamentos
                   SET forma_pagamento = @forma_pagamento,
                       ativo = @ativo
                 WHERE id_forma_pagamento = @id;
                """, con, tx);
            Parametros(cmd, f);
            cmd.Parameters.AddWithValue("@id", f.IdFormaPagamento);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM formas_pagamentos WHERE id_forma_pagamento = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, FormasPagamento f)
    {
        cmd.Parameters.AddWithValue("@forma_pagamento", f.FormaPagamento);
        cmd.Parameters.AddWithValue("@ativo", (object?)f.Ativo ?? DBNull.Value);
    }

    private static FormasPagamento Mapear(NpgsqlDataReader rd) => new()
    {
        IdFormaPagamento = rd.GetInt32(rd.GetOrdinal("id_forma_pagamento")),
        FormaPagamento = rd.GetString(rd.GetOrdinal("forma_pagamento")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}