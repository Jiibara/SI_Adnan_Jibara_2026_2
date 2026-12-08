using Npgsql;
using SistemaKaneko.Models;
using System.Data;

namespace SistemaKaneko.Data;

public class FornecedoresRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_fornecedor, tipo_pessoa, fornecedor, nome_fantasia, logradouro, numero, " +
        "complemento, bairro, cep, id_cidade, fone, email, site, rg_inscest, " +
        "cpf_cnpj, id_condicao, ativo, data_criacao, data_ultima_alteracao, " +
        "id_usuario_ultima_alteracao";

    public async Task<IEnumerable<Fornecedores>> ListarAsync()
    {
        var lista = new List<Fornecedores>();

        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM fornecedores ORDER BY id_fornecedor ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await rd.CloseAsync();

        var cidades = await ListarCidadesAsync(lista.Select(f => f.IdCidade).OfType<int>());
        var condicoes = await ListarCondicoesAsync(lista.Select(f => f.IdCondicaoPagamento).OfType<int>());

        foreach (var f in lista)
        {
            if (f.IdCidade is int idCidade) f.Cidade = cidades.GetValueOrDefault(idCidade);
            if (f.IdCondicaoPagamento is int idCondicaoPagamento) f.Condicao = condicoes.GetValueOrDefault(idCondicaoPagamento);
        }

        return lista;
    }

    public async Task<Fornecedores?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM fornecedores WHERE id_fornecedor = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var f = Mapear(rd);
        await rd.CloseAsync();

        if (f.IdCidade.HasValue)
            f.Cidade = await ObterCidadeAsync(f.IdCidade.Value);

        if (f.IdCondicaoPagamento.HasValue)
            f.Condicao = await ObterCondicaoAsync(f.IdCondicaoPagamento.Value);

        return f;
    }

    // Com f.Emails/f.Telefones preenchidos, grava também os contatos (o principal vai para fone/email).
    public async Task<Fornecedores> InserirAsync(Fornecedores f)
    {
        var contatos = ContatosRepository.PrepararCadastro(f.Emails, f.Telefones);
        if (contatos is { } principal) (f.Email, f.Fone) = principal;

        f.IdFornecedor = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO fornecedores
                    (tipo_pessoa, fornecedor, nome_fantasia, logradouro, numero,
                     complemento, bairro, cep, id_cidade, fone, email, site,
                     rg_inscest, cpf_cnpj, id_condicao, ativo)
                VALUES
                    (@tipoPessoa, @fornecedor, @nomeFantasia, @logradouro, @numero,
                     @complemento, @bairro, @cep, @idCidade, @fone, @email, @site,
                     @rgInscEst, @cpfCnpj, @idCondicao, @ativo)
                RETURNING id_fornecedor;
                """, con, tx);

            Parametros(cmd, f);
            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Fornecedores, id, f.Emails!, f.Telefones!);

            return id;
        });

        return f;
    }

    public async Task AtualizarAsync(Fornecedores f)
    {
        var contatos = ContatosRepository.PrepararCadastro(f.Emails, f.Telefones);
        if (contatos is { } principal) (f.Email, f.Fone) = principal;

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE fornecedores
                   SET tipo_pessoa = @tipoPessoa,
                       fornecedor = @fornecedor,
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
                       id_condicao = @idCondicao,
                       ativo = @ativo
                 WHERE id_fornecedor = @id;
                """, con, tx);

            Parametros(cmd, f);
            cmd.Parameters.AddWithValue("@id", f.IdFornecedor);

            await cmd.ExecuteNonQueryAsync();

            if (contatos is not null)
                await ContatosRepository.GravarAsync(con, tx, CadastroContato.Fornecedores, f.IdFornecedor, f.Emails!, f.Telefones!);
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM fornecedores WHERE id_fornecedor = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Fornecedores f)
    {
        cmd.Parameters.AddWithValue("@tipoPessoa", f.TipoPessoa);
        cmd.Parameters.AddWithValue("@fornecedor", (object?)f.Fornecedor ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@nomeFantasia", (object?)f.NomeFantasia ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@logradouro", (object?)f.Logradouro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@numero", (object?)f.Numero ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@complemento", (object?)f.Complemento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bairro", (object?)f.Bairro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cep", (object?)f.Cep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCidade", (object?)f.IdCidade ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@fone", (object?)f.Fone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@email", (object?)f.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@site", (object?)f.Site ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rgInscEst", (object?)f.RgInscEst ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cpfCnpj", (object?)f.CpfCnpj ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idCondicao", (object?)f.IdCondicaoPagamento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)f.Ativo ?? DBNull.Value);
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

    private static Fornecedores Mapear(NpgsqlDataReader rd) => new()
    {
        IdFornecedor = rd.GetInt32(rd.GetOrdinal("id_fornecedor")),
        TipoPessoa = rd.GetString(rd.GetOrdinal("tipo_pessoa")),
        Fornecedor = rd.IsDBNull(rd.GetOrdinal("fornecedor")) ? null : rd.GetString(rd.GetOrdinal("fornecedor")),
        NomeFantasia = rd.IsDBNull(rd.GetOrdinal("nome_fantasia")) ? null : rd.GetString(rd.GetOrdinal("nome_fantasia")),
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
        IdCondicaoPagamento = rd.IsDBNull(rd.GetOrdinal("id_condicao")) ? null : rd.GetInt32(rd.GetOrdinal("id_condicao")),
        Ativo = !rd.IsDBNull(rd.GetOrdinal("ativo")) && rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}