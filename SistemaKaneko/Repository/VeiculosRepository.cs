using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class VeiculosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_veiculo, modelo, id_marca, placa_veiculo, placa_mercosul, " +
        "id_estado, antt, ativo, data_criacao, data_ultima_alteracao, " +
        "id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Veiculos>> ListarAsync()
    {
        var lista = new List<Veiculos>();

        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM veiculos ORDER BY id_veiculo ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        var estados = await ListarEstadosAsync(lista.Select(v => v.IdEstado).OfType<int>());
        var marcas = await ListarMarcasAsync(lista.Select(v => v.IdMarca).OfType<int>());

        foreach (var v in lista)
        {
            if (v.IdEstado is int idEstado) v.Estado = estados.GetValueOrDefault(idEstado);
            if (v.IdMarca is int idMarca) v.Marca = marcas.GetValueOrDefault(idMarca);
        }

        return lista;
    }

    public async Task<Veiculos?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM veiculos WHERE id_veiculo = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var v = Mapear(rd);
        await rd.CloseAsync();

        if (v.IdEstado.HasValue)
            v.Estado = await ObterEstadoAsync(v.IdEstado.Value);

        if (v.IdMarca.HasValue)
            v.Marca = await ObterMarcaAsync(v.IdMarca.Value);

        return v;
    }

    public async Task<Veiculos> InserirAsync(Veiculos v)
    {
        v.IdVeiculo = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO veiculos
                    (modelo, id_marca, placa_veiculo, placa_mercosul, id_estado, antt, ativo)
                VALUES
                    (@modelo, @idMarca, @placaVeic, @placaMercoSul, @idEstado, @antt, @ativo)
                RETURNING id_veiculo;
                """, con, tx);

            Parametros(cmd, v);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });

        return v;
    }

    public async Task AtualizarAsync(Veiculos v)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE veiculos
                   SET modelo = @modelo,
                       id_marca = @idMarca,
                       placa_veiculo = @placaVeic,
                       placa_mercosul = @placaMercoSul,
                       id_estado = @idEstado,
                       antt = @antt,
                       ativo = @ativo
                 WHERE id_veiculo = @id;
                """, con, tx);

            Parametros(cmd, v);
            cmd.Parameters.AddWithValue("@id", v.IdVeiculo);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM veiculos WHERE id_veiculo = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Veiculos v)
    {
        cmd.Parameters.AddWithValue("@modelo", (object?)v.Modelo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idMarca", (object?)v.IdMarca ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@placaVeic", (object?)v.PlacaVeiculo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@placaMercoSul", (object?)v.PlacaMercoSul ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idEstado", (object?)v.IdEstado ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@antt", (object?)v.CodANTT ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)v.Ativo ?? DBNull.Value);
    }

    private async Task<Estados?> ObterEstadoAsync(int id) =>
        (await ListarEstadosAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, Estados>> ListarEstadosAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, Estados>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM estados
            WHERE id_estado = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new Estados
            {
                IdEstado = rd.GetInt32(rd.GetOrdinal("id_estado")),
                Estado = rd.GetString(rd.GetOrdinal("estado")),
                Uf = rd.GetString(rd.GetOrdinal("uf")),
                IdPais = rd.IsDBNull(rd.GetOrdinal("id_pais")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_pais")),
                Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
                DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
                DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
            };
            mapa[item.IdEstado] = item;
        }

        return mapa;
    }

    private async Task<Marcas?> ObterMarcaAsync(int id) =>
        (await ListarMarcasAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, Marcas>> ListarMarcasAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, Marcas>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM marcas
            WHERE id_marca = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new Marcas
            {
                IdMarca = rd.GetInt32(rd.GetOrdinal("id_marca")),
                Marca = rd.GetString(rd.GetOrdinal("marca")),
                Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
                DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
                DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
            };
            mapa[item.IdMarca] = item;
        }

        return mapa;
    }

    private static Veiculos Mapear(NpgsqlDataReader rd) => new()
    {
        IdVeiculo = rd.GetInt32(rd.GetOrdinal("id_veiculo")),
        Modelo = rd.IsDBNull(rd.GetOrdinal("modelo")) ? null : rd.GetString(rd.GetOrdinal("modelo")),
        IdMarca = rd.IsDBNull(rd.GetOrdinal("id_marca")) ? null : rd.GetInt32(rd.GetOrdinal("id_marca")),
        PlacaVeiculo = rd.IsDBNull(rd.GetOrdinal("placa_veiculo")) ? null : rd.GetString(rd.GetOrdinal("placa_veiculo")),
        PlacaMercoSul = rd.IsDBNull(rd.GetOrdinal("placa_mercosul")) ? null : rd.GetString(rd.GetOrdinal("placa_mercosul")),
        IdEstado = rd.IsDBNull(rd.GetOrdinal("id_estado")) ? null : rd.GetInt32(rd.GetOrdinal("id_estado")),
        CodANTT = rd.IsDBNull(rd.GetOrdinal("antt")) ? null : rd.GetString(rd.GetOrdinal("antt")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}