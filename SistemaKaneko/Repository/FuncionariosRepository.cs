using Npgsql;
using SistemaKaneko.Models;
using System.Data;

namespace SistemaKaneko.Data;

public class FuncionariosRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "f.id_funcionario, f.tipo_pessoa, f.funcionario, f.apelido, " +
        "f.logradouro, f.numero, f.complemento, f.bairro, f.cep, " +
        "f.id_cidade, f.fone, f.email, f.rg_inscest, f.cpf_cnpj, " +
        "f.tipo_cnh, f.numero_cnh, f.validade_cnh, f.data_nascimento, " +
        "f.sexo, f.data_admissao, f.data_demissao, f.salario, " +
        "f.id_funcao_funcionario, f.ativo, f.data_criacao, " +
        "f.data_ultima_alteracao, f.id_usuario_ultima_alteracao, " +
        "c.cidade, c.ddd, c.ativo AS cidade_ativo, c.id_estado, " +
        "e.uf, e.estado, e.id_pais, e.ativo AS estado_ativo, " +
        "ff.funcao_funcionario, ff.salario_base, " +
        "ff.tipo_cnh AS funcao_tipo_cnh, ff.ativo AS funcao_ativo";

    public async Task<IEnumerable<Funcionarios>> ListarAsync()
    {
        var lista = new List<Funcionarios>();
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM Funcionarios f
              LEFT JOIN Cidades c ON c.id_cidade = f.id_cidade
              LEFT JOIN Estados e ON e.id_estado = c.id_estado
              LEFT JOIN Funcoes_Funcionarios ff
                     ON ff.id_funcao_funcionario = f.id_funcao_funcionario
             ORDER BY f.id_funcionario ASC
            """);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<Funcionarios?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand($"""
            SELECT {Colunas}
              FROM Funcionarios f
              LEFT JOIN Cidades c ON c.id_cidade = f.id_cidade
              LEFT JOIN Estados e ON e.id_estado = c.id_estado
              LEFT JOIN Funcoes_Funcionarios ff
                     ON ff.id_funcao_funcionario = f.id_funcao_funcionario
             WHERE f.id_funcionario = @id
            """);
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<Funcionarios> InserirAsync(Funcionarios f)
    {
        f.IdFuncionario = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO Funcionarios (
                tipo_pessoa, funcionario, apelido, logradouro, numero,
                complemento, bairro, cep, id_cidade, fone, email,
                rg_inscest, cpf_cnpj, tipo_cnh, numero_cnh, validade_cnh,
                data_nascimento, sexo, data_admissao, data_demissao,
                salario, id_funcao_funcionario, ativo
            )
            VALUES (
                @tipo_pessoa, @funcionario, @apelido, @logradouro, @numero,
                @complemento, @bairro, @cep, @id_cidade, @fone, @email,
                @rg_inscest, @cpf_cnpj, @tipo_cnh, @numero_cnh, @validade_cnh,
                @data_nascimento, @sexo, @data_admissao, @data_demissao,
                @salario, @id_funcao_funcionario, @ativo
            )
            RETURNING id_funcionario;
            """, con, tx);
            Parametros(cmd, f);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return f;
    }

    public async Task AtualizarAsync(Funcionarios f)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE Funcionarios
                   SET tipo_pessoa = @tipo_pessoa,
                       funcionario = @funcionario,
                       apelido = @apelido,
                       logradouro = @logradouro,
                       numero = @numero,
                       complemento = @complemento,
                       bairro = @bairro,
                       cep = @cep,
                       id_cidade = @id_cidade,
                       fone = @fone,
                       email = @email,
                       rg_inscest = @rg_inscest,
                       cpf_cnpj = @cpf_cnpj,
                       tipo_cnh = @tipo_cnh,
                       numero_cnh = @numero_cnh,
                       validade_cnh = @validade_cnh,
                       data_nascimento = @data_nascimento,
                       sexo = @sexo,
                       data_admissao = @data_admissao,
                       data_demissao = @data_demissao,
                       salario = @salario,
                       id_funcao_funcionario = @id_funcao_funcionario,
                       ativo = @ativo
                 WHERE id_funcionario = @id;
                """, con, tx);

            Parametros(cmd, f);
            cmd.Parameters.AddWithValue("@id", f.IdFuncionario);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM Funcionarios WHERE id_funcionario = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, Funcionarios f)
    {
        cmd.Parameters.AddWithValue("@tipo_pessoa", f.TipoPessoa);
        cmd.Parameters.AddWithValue("@funcionario", f.Funcionario);
        cmd.Parameters.AddWithValue("@apelido", f.Apelido);
        cmd.Parameters.AddWithValue("@logradouro", (object?)f.Logradouro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@numero", (object?)f.Numero ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@complemento", (object?)f.Complemento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bairro", (object?)f.Bairro ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cep", (object?)f.Cep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id_cidade", f.IdCidade > 0 ? f.IdCidade : DBNull.Value);
        cmd.Parameters.AddWithValue("@fone", (object?)f.Fone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@email", (object?)f.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rg_inscest", (object?)f.RgInscEst ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cpf_cnpj", (object?)f.CpfCnpj ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@tipo_cnh", (object?)f.TipoCnh ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@numero_cnh", f.NumeroCnh > 0 ? f.NumeroCnh : DBNull.Value);
        cmd.Parameters.AddWithValue("@validade_cnh", (object?)f.ValidadeCnh ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@data_nascimento", (object?)f.DataNascimento ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@sexo", (object?)f.Sexo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@data_admissao", (object?)f.DataAdmissao ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@data_demissao", (object?)f.DataDemissao ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@salario", f.Salario);
        cmd.Parameters.AddWithValue("@id_funcao_funcionario",
            f.IdFuncaoFuncionario > 0 ? f.IdFuncaoFuncionario : DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", f.Ativo);
    }

    private static Funcionarios Mapear(NpgsqlDataReader rd) => new()
    {
        IdFuncionario = rd.GetInt32(rd.GetOrdinal("id_funcionario")),
        TipoPessoa = rd.IsDBNull(rd.GetOrdinal("tipo_pessoa")) ? "" : rd.GetString(rd.GetOrdinal("tipo_pessoa")).Trim(),
        Funcionario = rd.GetString(rd.GetOrdinal("funcionario")),
        Apelido = rd.GetString(rd.GetOrdinal("apelido")),
        Logradouro = rd.IsDBNull(rd.GetOrdinal("logradouro")) ? null : rd.GetString(rd.GetOrdinal("logradouro")),
        Numero = rd.IsDBNull(rd.GetOrdinal("numero")) ? null : rd.GetInt32("numero"),
        Complemento = rd.IsDBNull(rd.GetOrdinal("complemento")) ? null : rd.GetString(rd.GetOrdinal("complemento")),
        Bairro = rd.IsDBNull(rd.GetOrdinal("bairro")) ? null : rd.GetString(rd.GetOrdinal("bairro")),
        Cep = rd.IsDBNull(rd.GetOrdinal("cep")) ? null : rd.GetString(rd.GetOrdinal("cep")),
        IdCidade = rd.IsDBNull(rd.GetOrdinal("id_cidade")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_cidade")),
        Fone = rd.IsDBNull(rd.GetOrdinal("fone")) ? null : rd.GetString(rd.GetOrdinal("fone")),
        Email = rd.IsDBNull(rd.GetOrdinal("email")) ? null : rd.GetString(rd.GetOrdinal("email")),
        RgInscEst = rd.IsDBNull(rd.GetOrdinal("rg_inscest")) ? null : rd.GetString(rd.GetOrdinal("rg_inscest")),
        CpfCnpj = rd.IsDBNull(rd.GetOrdinal("cpf_cnpj")) ? null : rd.GetString(rd.GetOrdinal("cpf_cnpj")),
        TipoCnh = rd.IsDBNull(rd.GetOrdinal("tipo_cnh")) ? "" : rd.GetString(rd.GetOrdinal("tipo_cnh")),
        NumeroCnh = rd.IsDBNull(rd.GetOrdinal("numero_cnh")) ? 0 : rd.GetInt32(rd.GetOrdinal("numero_cnh")),
        ValidadeCnh = rd.IsDBNull(rd.GetOrdinal("validade_cnh")) ? null : rd.GetFieldValue<DateOnly>(rd.GetOrdinal("validade_cnh")),
        DataNascimento = rd.IsDBNull(rd.GetOrdinal("data_nascimento")) ? null : rd.GetFieldValue<DateOnly>(rd.GetOrdinal("data_nascimento")),
        Sexo = rd.IsDBNull(rd.GetOrdinal("sexo")) ? "" : rd.GetString(rd.GetOrdinal("sexo")).Trim(),
        DataAdmissao = rd.IsDBNull(rd.GetOrdinal("data_admissao")) ? null : rd.GetFieldValue<DateOnly>(rd.GetOrdinal("data_admissao")),
        DataDemissao = rd.IsDBNull(rd.GetOrdinal("data_demissao")) ? null : rd.GetFieldValue<DateOnly>(rd.GetOrdinal("data_demissao")),
        Salario = rd.GetDecimal(rd.GetOrdinal("salario")),
        IdFuncaoFuncionario = rd.IsDBNull(rd.GetOrdinal("id_funcao_funcionario")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_funcao_funcionario")),
        Ativo = !rd.IsDBNull(rd.GetOrdinal("ativo")) && rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao")),
        Cidade = rd.IsDBNull(rd.GetOrdinal("id_cidade")) ? null : new Cidades
        {
            IdCidade = rd.GetInt32(rd.GetOrdinal("id_cidade")),
            Cidade = rd.IsDBNull(rd.GetOrdinal("cidade")) ? "" : rd.GetString(rd.GetOrdinal("cidade")),
            DDD = rd.IsDBNull(rd.GetOrdinal("ddd")) ? null : rd.GetString(rd.GetOrdinal("ddd")),
            IdEstado = rd.IsDBNull(rd.GetOrdinal("id_estado")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_estado")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("cidade_ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("cidade_ativo")),
            Estado = rd.IsDBNull(rd.GetOrdinal("id_estado")) ? null : new Estados
            {
                IdEstado = rd.GetInt32(rd.GetOrdinal("id_estado")),
                Uf = rd.IsDBNull(rd.GetOrdinal("uf")) ? null : rd.GetString(rd.GetOrdinal("uf")).TrimEnd(),
                Estado = rd.IsDBNull(rd.GetOrdinal("estado")) ? null : rd.GetString(rd.GetOrdinal("estado")),
                IdPais = rd.IsDBNull(rd.GetOrdinal("id_pais")) ? 0 : rd.GetInt32(rd.GetOrdinal("id_pais")),
                Ativo = !rd.IsDBNull(rd.GetOrdinal("estado_ativo")) && rd.GetBoolean(rd.GetOrdinal("estado_ativo"))
            }
        },
        Funcao = rd.IsDBNull(rd.GetOrdinal("id_funcao_funcionario")) ? null : new FuncoesFuncionario
        {
            IdFuncaoFuncionario = rd.GetInt32(rd.GetOrdinal("id_funcao_funcionario")),
            FuncaoFuncionario = rd.IsDBNull(rd.GetOrdinal("funcao_funcionario")) ? "" : rd.GetString(rd.GetOrdinal("funcao_funcionario")),
            SalarioBase = rd.IsDBNull(rd.GetOrdinal("salario_base")) ? 0 : rd.GetDecimal(rd.GetOrdinal("salario_base")),
            TipoCnh = rd.IsDBNull(rd.GetOrdinal("funcao_tipo_cnh")) ? null : rd.GetString(rd.GetOrdinal("funcao_tipo_cnh")),
            Ativo = rd.IsDBNull(rd.GetOrdinal("funcao_ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("funcao_ativo"))
        }
    };
}