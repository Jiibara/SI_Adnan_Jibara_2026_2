using Npgsql;
using SistemaKaneko.Models;
using System.Data;

namespace SistemaKaneko.Data;

public class ClientesRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_cliente, tipo_pessoa, cliente, apelido, logradouro, numero, " +
        "complemento, bairro, cep, id_cidade, fone, email, rg_inscest, " +
        "cpf_cnpj, data_nascimento, sexo, id_condicao_pagamento, " +
        "limite_credito, ativo, data_criacao, data_ultima_alteracao, " +
        "id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Clientes>> ListarAsync()
    {
        var lista = new List<Clientes>();

        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM clientes ORDER BY id_cliente ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        var cidades = await ListarCidadesAsync(lista.Select(c => c.IdCidade).OfType<int>());
        var condicoes = await ListarCondicoesAsync(lista.Select(c => c.IdCondicaoPagamento).OfType<int>());

        foreach (var c in lista)
        {
            if (c.IdCidade is int idCidade) c.Cidade = cidades.GetValueOrDefault(idCidade);
            if (c.IdCondicaoPagamento is int idCondicaoPagamento) c.Condicao = condicoes.GetValueOrDefault(idCondicaoPagamento);
        }

        return lista;
    }

    public async Task<Clientes?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM clientes WHERE id_cliente = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var c = Mapear(rd);
        await rd.CloseAsync();

        if (c.IdCidade.HasValue)
            c.Cidade = await ObterCidadeAsync(c.IdCidade.Value);

        if (c.IdCondicaoPagamento.HasValue)
            c.Condicao = await ObterCondicaoAsync(c.IdCondicaoPagamento.Value);

        return c;
    }

    // Com c.Emails/c.Telefones preenchidos, grava também os contatos (o principal vai para fone/email).
    public async Task<Clientes> InserirAsync(Clientes c)
    {
        var contatos = ContatosRepository.PrepararCadastro(c.Emails, c.Telefones);
        if (contatos is { } principal) (c.Email, c.Fone) = principal;

        c.IdCliente = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO clientes
                    (tipo_pessoa, cliente, apelido, logradouro, numero, complemento,
                     bairro, cep, id_cidade, fone, email, rg_inscest, cpf_cnpj,
                     data_nascimento, sexo, id_condicao_pagamento, limite_credito, ativo)
                VALUES
                    (@tipoPessoa, @cliente, @apelido, @logradouro, @numero, @complemento,
                     @bairro, @cep, @idCidade, @fone, @email, @rgInscEst, @cpfCnpj,
                     @dataNascimento, @sexo, @idCondicaoPagamento, @limiteCredito, @ativo)
                RETURNING id_cliente;
                """, con, tx);

            Parametros(cmd, c);
            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Clientes, id, c.Emails!, c.Telefones!);

            return id;
        });

        return c;
    }

    public async Task AtualizarAsync(Clientes c)
    {
        var contatos = ContatosRepository.PrepararCadastro(c.Emails, c.Telefones);
        if (contatos is { } principal) (c.Email, c.Fone) = principal;

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE clientes
                   SET tipo_pessoa = @tipoPessoa,
                       cliente = @cliente,
                       apelido = @apelido,
                       logradouro = @logradouro,
                       numero = @numero,
                       complemento = @complemento,
                       bairro = @bairro,
                       cep = @cep,
                       id_cidade = @idCidade,
                       fone = @fone,
                       email = @email,
                       rg_inscest = @rgInscEst,
                       cpf_cnpj = @cpfCnpj,
                       data_nascimento = @dataNascimento,
                       sexo = @sexo,
                       id_condicao_pagamento = @idCondicaoPagamento,
                       limite_credito = @limiteCredito,
                       ativo = @ativo
                 WHERE id_cliente = @id;
                """, con, tx);

            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCliente);

            await cmd.ExecuteNonQueryAsync();

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Clientes, c.IdCliente, c.Emails!, c.Telefones!);
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM clientes WHERE id_cliente = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Clientes c)
    {
        cmd.Parameters.AddWithValue("@tipoPessoa", c.TipoPessoa);
        cmd.Parameters.AddWithValue("@cliente", c.Cliente);
        cmd.Parameters.AddWithValue("@apelido", c.Apelido);
        cmd.Parameters.AddWithValue("@logradouro", (object?)c.Logradouro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@numero", (object?)c.Numero ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@complemento", (object?)c.Complemento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bairro", (object?)c.Bairro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cep", (object?)c.Cep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCidade", (object?)c.IdCidade ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@fone", (object?)c.Fone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@email", (object?)c.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rgInscEst", (object?)c.RgInscEst ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cpfCnpj", (object?)c.CpfCnpj ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dataNascimento", (object?)c.DataNascimento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@sexo", (object?)c.Sexo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCondicaoPagamento", (object?)c.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@limiteCredito", c.LimiteCredito);
        cmd.Parameters.AddWithValue("@ativo", (object?)c.Ativo ?? DBNull.Value);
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

    private async Task<CondicaoPagamentos?> ObterCondicaoAsync(int id) =>
        (await ListarCondicoesAsync([id])).GetValueOrDefault(id);

    // Uma consulta só para todos os ids (a listagem não faz uma consulta por linha).
    private async Task<Dictionary<int, CondicaoPagamentos>> ListarCondicoesAsync(IEnumerable<int> ids)
    {
        var mapa = new Dictionary<int, CondicaoPagamentos>();
        var lista = ids.Distinct().ToArray();
        if (lista.Length == 0) return mapa;

        await using var cmd = db.CreateCommand("""
            SELECT *
            FROM condicoes_pagamentos
            WHERE id_condicao_pagamento = ANY(@ids)
            """);
        cmd.Parameters.AddWithValue("@ids", lista);

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            var item = new CondicaoPagamentos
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
            mapa[item.IdCondicaoPagamento] = item;
        }

        return mapa;
    }

    private static Clientes Mapear(NpgsqlDataReader rd) => new()
    {
        IdCliente = rd.GetInt32(rd.GetOrdinal("id_cliente")),
        TipoPessoa = rd.GetString(rd.GetOrdinal("tipo_pessoa")),
        Cliente = rd.GetString(rd.GetOrdinal("cliente")),
        Apelido = rd.GetString(rd.GetOrdinal("apelido")),
        Logradouro = rd.IsDBNull(rd.GetOrdinal("logradouro")) ? null : rd.GetString(rd.GetOrdinal("logradouro")),
        Numero = rd.IsDBNull(rd.GetOrdinal("numero")) ? null : rd.GetInt32("numero"),
        Complemento = rd.IsDBNull(rd.GetOrdinal("complemento")) ? null : rd.GetString(rd.GetOrdinal("complemento")),
        Bairro = rd.IsDBNull(rd.GetOrdinal("bairro")) ? null : rd.GetString(rd.GetOrdinal("bairro")),
        Cep = rd.IsDBNull(rd.GetOrdinal("cep")) ? null : rd.GetString(rd.GetOrdinal("cep")),
        IdCidade = rd.IsDBNull(rd.GetOrdinal("id_cidade")) ? null : rd.GetInt32(rd.GetOrdinal("id_cidade")),
        Fone = rd.IsDBNull(rd.GetOrdinal("fone")) ? null : rd.GetString(rd.GetOrdinal("fone")),
        Email = rd.IsDBNull(rd.GetOrdinal("email")) ? null : rd.GetString(rd.GetOrdinal("email")),
        RgInscEst = rd.IsDBNull(rd.GetOrdinal("rg_inscest")) ? null : rd.GetString(rd.GetOrdinal("rg_inscest")),
        CpfCnpj = rd.IsDBNull(rd.GetOrdinal("cpf_cnpj")) ? null : rd.GetString(rd.GetOrdinal("cpf_cnpj")),
        DataNascimento = rd.IsDBNull(rd.GetOrdinal("data_nascimento")) ? null : DateOnly.FromDateTime(rd.GetDateTime(rd.GetOrdinal("data_nascimento"))),
        Sexo = rd.IsDBNull(rd.GetOrdinal("sexo")) ? null : rd.GetString(rd.GetOrdinal("sexo")),
        IdCondicaoPagamento = rd.IsDBNull(rd.GetOrdinal("id_condicao_pagamento")) ? null : rd.GetInt32(rd.GetOrdinal("id_condicao_pagamento")),
        LimiteCredito = rd.IsDBNull(rd.GetOrdinal("limite_credito")) ? 0 : rd.GetInt32(rd.GetOrdinal("limite_credito")),
        Ativo = !rd.IsDBNull(rd.GetOrdinal("ativo")) && rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}