using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class SituacoesOsRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_situacao_os, situacao_os, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<SituacoesOS>> ListarAsync()
    {
        var lista = new List<SituacoesOS>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM situacoes_os ORDER BY id_situacao_os ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<SituacoesOS?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM situacoes_os WHERE id_situacao_os = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<SituacoesOS> InserirAsync(SituacoesOS p)
    {
        p.IdSituacaoOs = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO situacoes_os (situacao_os, ativo)
            VALUES (@situacao_os, @ativo)
            RETURNING id_situacao_os;
            """, con, tx);
            Parametros(cmd, p);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return p;
    }
    public async Task AtualizarAsync(SituacoesOS p)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE situacoes_os
                   SET situacao_os = @situacao_os,
                       ativo = @ativo
                 WHERE id_situacao_os = @id;
                """, con, tx);
            Parametros(cmd, p);
            cmd.Parameters.AddWithValue("@id", p.IdSituacaoOs);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM situacoes_os WHERE id_situacao_os = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, SituacoesOS p)
    {
        cmd.Parameters.AddWithValue("@situacao_os", p.SituacaoOs);
        cmd.Parameters.AddWithValue("@ativo", (object?)p.Ativo ?? DBNull.Value);
    }

    private static SituacoesOS Mapear(NpgsqlDataReader rd) => new()
    {
        IdSituacaoOs = rd.GetInt32(rd.GetOrdinal("id_situacao_os")),
        SituacaoOs = rd.GetString(rd.GetOrdinal("situacao_os")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}