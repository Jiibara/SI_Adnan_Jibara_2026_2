using Npgsql;
using SistemaKaneko.Models;
using System.Data;

namespace SistemaKaneko.Data;

public class TransportadoresRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_transportador, tipo_pessoa, transportador, nome_fantasia, " +
        "logradouro, numero, complemento, bairro, cep, id_cidade, fone, " +
        "email, site, rg_inscest, cpf_cnpj, id_veiculo, ativo";

    public async Task<IEnumerable<Transportadores>> ListarAsync()
    {
        var lista = new List<Transportadores>();

        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM transportadores ORDER BY id_transportador ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        var cidades = await ListarCidadesAsync(lista.Select(t => t.IdCidade).OfType<int>());
        var veiculos = await ListarVeiculosAsync(lista.Select(t => t.IdVeiculo).OfType<int>());

        foreach (var t in lista)
        {
            if (t.IdCidade is int idCidade) t.Cidade = cidades.GetValueOrDefault(idCidade);
            if (t.IdVeiculo is int idVeiculo) t.Veiculo = veiculos.GetValueOrDefault(idVeiculo);
        }

        return lista;
    }

    public async Task<Transportadores?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM transportadores WHERE id_transportador = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var t = Mapear(rd);
        await rd.CloseAsync();

        if (t.IdCidade.HasValue)
            t.Cidade = await ObterCidadeAsync(t.IdCidade.Value);

        if (t.IdVeiculo.HasValue)
            t.Veiculo = await ObterVeiculoAsync(t.IdVeiculo.Value);

        return t;
    }

    // Com t.Emails/t.Telefones preenchidos, grava também os contatos (o principal vai para fone/email).
    public async Task<Transportadores> InserirAsync(Transportadores t)
    {
        var contatos = ContatosRepository.PrepararCadastro(t.Emails, t.Telefones);
        if (contatos is { } principal) (t.Email, t.Fone) = principal;

        t.IdTransportador = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO transportadores
                    (tipo_pessoa, transportador, nome_fantasia, logradouro, numero,
                     complemento, bairro, cep, id_cidade, fone, email, site,
                     rg_inscest, cpf_cnpj, id_veiculo, ativo)
                VALUES
                    (@tipoPessoa, @transportador, @nomeFantasia, @logradouro, @numero,
                     @complemento, @bairro, @cep, @idCidade, @fone, @email, @site,
                     @rgInscEst, @cpfCnpj, @idVeiculo, @ativo)
                RETURNING id_transportador;
                """, con, tx);

            Parametros(cmd, t);
            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Transportadores, id, t.Emails!, t.Telefones!);

            return id;
        });

        return t;
    }
    public async Task AtualizarAsync(Transportadores t)
    {
        var contatos = ContatosRepository.PrepararCadastro(t.Emails, t.Telefones);
        if (contatos is { } principal) (t.Email, t.Fone) = principal;

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE transportadores
                   SET tipo_pessoa = @tipoPessoa,
                       transportador = @transportador,
                       nome_fantasia = @nomeFantasia,
                       logradouro = @logradouro,
                       numero = @numero,
                       complemento = @complemento,
                       bairro = @bairro,
                       cep = @cep,
                       id_cidade = @idCidade,
                       fone = @fone,
                       email = @email,
                       site = @site,
                       rg_inscest = @rgInscEst,
                       cpf_cnpj = @cpfCnpj,
                       id_veiculo = @idVeiculo,
                       ativo = @ativo
                 WHERE id_transportador = @id;
                """, con, tx);

            Parametros(cmd, t);
            cmd.Parameters.AddWithValue("@id", t.IdTransportador);

            await cmd.ExecuteNonQueryAsync();

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Transportadores, t.IdTransportador, t.Emails!, t.Telefones!);
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM transportadores WHERE id_transportador = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Transportadores t)
    {
        cmd.Parameters.AddWithValue("@tipoPessoa", (object?)t.TipoPessoa ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@transportador", (object?)t.Transportador ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@nomeFantasia", (object?)t.NomeFantasia ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@logradouro", (object?)t.Logradouro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@numero", (object?)t.Numero ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@complemento", (object?)t.Complemento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bairro", (object?)t.Bairro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cep", (object?)t.Cep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCidade", (object?)t.IdCidade ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@fone", (object?)t.Fone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@email", (object?)t.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@site", (object?)t.Site ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rgInscEst", (object?)t.RgInscEst ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cpfCnpj", (object?)t.CpfCnpj ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idVeiculo", (object?)t.IdVeiculo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)t.Ativo ?? DBNull.Value);
    }

    private async Task<Cidades?> ObterCidadeAsync(int id) =>
        (await ListarCidadesAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, Cidades>> ListarCidadesAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, Cidades>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM cidades
            WHERE id_cidade = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new Cidades
            {
                IdCidade = rd.GetInt32(rd.GetOrdinal("id_cidade")),
                Cidade = rd.GetString(rd.GetOrdinal("cidade")),
                IdEstado = rd.IsDBNull(rd.GetOrdinal("id_estado")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_estado")),
                Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? false : rd.GetBoolean(rd.GetOrdinal("ativo")),
                DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
                DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
                IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
            };
            mapa[item.IdCidade] = item;
        }

        return mapa;
    }

    private async Task<Veiculos?> ObterVeiculoAsync(int id) =>
        (await ListarVeiculosAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, Veiculos>> ListarVeiculosAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, Veiculos>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM veiculos
            WHERE id_veiculo = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new Veiculos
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
            mapa[item.IdVeiculo] = item;
        }

        return mapa;
    }

    private static Transportadores Mapear(NpgsqlDataReader rd) => new()
    {
        IdTransportador = rd.GetInt32(rd.GetOrdinal("id_transportador")),
        TipoPessoa = rd.IsDBNull(rd.GetOrdinal("tipo_pessoa")) ? null : rd.GetString(rd.GetOrdinal("tipo_pessoa")).Trim(),
        Transportador = rd.IsDBNull(rd.GetOrdinal("transportador")) ? null : rd.GetString(rd.GetOrdinal("transportador"))!,
        NomeFantasia = rd.IsDBNull(rd.GetOrdinal("nome_fantasia")) ? null : rd.GetString(rd.GetOrdinal("nome_fantasia"))!,
        Logradouro = rd.IsDBNull(rd.GetOrdinal("logradouro")) ? null : rd.GetString(rd.GetOrdinal("logradouro")),
        Numero = rd.IsDBNull(rd.GetOrdinal("numero")) ? null : rd.GetInt32("numero"),
        Complemento = rd.IsDBNull(rd.GetOrdinal("complemento")) ? null : rd.GetString(rd.GetOrdinal("complemento")),
        Bairro = rd.IsDBNull(rd.GetOrdinal("bairro")) ? null : rd.GetString(rd.GetOrdinal("bairro")),
        Cep = rd.IsDBNull(rd.GetOrdinal("cep")) ? null : rd.GetString(rd.GetOrdinal("cep")),
        IdCidade = rd.IsDBNull(rd.GetOrdinal("id_cidade")) ? null : rd.GetInt32(rd.GetOrdinal("id_cidade")),
        Fone = rd.IsDBNull(rd.GetOrdinal("fone")) ? null : rd.GetString(rd.GetOrdinal("fone")),
        Email = rd.IsDBNull(rd.GetOrdinal("email")) ? null : rd.GetString(rd.GetOrdinal("email")),
        Site = rd.IsDBNull(rd.GetOrdinal("site")) ? null : rd.GetString(rd.GetOrdinal("site")),
        RgInscEst = rd.IsDBNull(rd.GetOrdinal("rg_inscest")) ? null : rd.GetString(rd.GetOrdinal("rg_inscest")),
        CpfCnpj = rd.IsDBNull(rd.GetOrdinal("cpf_cnpj")) ? null : rd.GetString(rd.GetOrdinal("cpf_cnpj")),
        IdVeiculo = rd.IsDBNull(rd.GetOrdinal("id_veiculo")) ? null : rd.GetInt32(rd.GetOrdinal("id_veiculo")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo"))
    };
}