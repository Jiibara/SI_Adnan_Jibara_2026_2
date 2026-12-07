using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class PaisesRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_pais, pais, sigla, ddi, moeda, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Paises>> ListarAsync()
    {
        var lista = new List<Paises>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM paises ORDER BY id_pais ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Paises?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM paises WHERE id_pais = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Paises> InserirAsync(Paises p)
    {
        p.IdPais = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO paises (pais, sigla, ddi, moeda, ativo)
            VALUES (@pais, @sigla, @ddi, @moeda, @ativo)
            RETURNING id_pais;
            """, con, tx);
            Parametros(cmd, p);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return p;
    }
    public async Task AtualizarAsync(Paises p)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE paises
                   SET pais = @pais,
                       sigla = @sigla,
                       ddi = @ddi,
                       moeda = @moeda,
                       ativo = @ativo
                 WHERE id_pais = @id;
                """, con, tx);
            Parametros(cmd, p);
            cmd.Parameters.AddWithValue("@id", p.IdPais);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM paises WHERE id_pais = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Paises p)
    {
        cmd.Parameters.AddWithValue("@pais", p.Pais);
        cmd.Parameters.AddWithValue("@sigla", (object?)p.Sigla ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ddi", (object?)p.Ddi ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@moeda", (object?)p.Moeda ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)p.Ativo ?? DBNull.Value);
    }

    private static Paises Mapear(NpgsqlDataReader rd) => new()
    {
        IdPais = rd.GetInt32(rd.GetOrdinal("id_pais")),
        Pais = rd.GetString(rd.GetOrdinal("pais")),
        Sigla = rd.IsDBNull(rd.GetOrdinal("sigla")) ? null : rd.GetString(rd.GetOrdinal("sigla")).TrimEnd(),
        Ddi = rd.IsDBNull(rd.GetOrdinal("ddi")) ? null : rd.GetString(rd.GetOrdinal("ddi")),
        Moeda = rd.IsDBNull(rd.GetOrdinal("moeda")) ? null : rd.GetString(rd.GetOrdinal("moeda")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}