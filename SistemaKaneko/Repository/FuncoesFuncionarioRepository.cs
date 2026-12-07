using Npgsql;
using SistemaKaneko.Models;

namespace SistemaKaneko.Data;

public class FuncoesFuncionarioRepository(NpgsqlDataSource db, Banco banco)
{
    private const string Colunas =
        "id_funcao_funcionario, funcao_funcionario, salario_base, tipo_cnh, ativo, " +
        "data_criacao, data_ultima_alteracao, id_usuario_ultima_alteracao";

    public async Task<IEnumerable<FuncoesFuncionario>> ListarAsync()
    {
        var lista = new List<FuncoesFuncionario>();
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM funcoes_funcionarios ORDER BY id_funcao_funcionario ASC");
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<FuncoesFuncionario?> ObterAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            $"SELECT {Colunas} FROM funcoes_funcionarios WHERE id_funcao_funcionario = @id");
        cmd.Parameters.AddWithValue("@id", id);

        await using var rd = await cmd.ExecuteReaderAsync();
        return await rd.ReadAsync() ? Mapear(rd) : null;
    }

    public async Task<FuncoesFuncionario> InserirAsync(FuncoesFuncionario f)
    {
        f.IdFuncaoFuncionario = await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
            INSERT INTO funcoes_funcionarios (funcao_funcionario, salario_base, tipo_cnh, ativo)
            VALUES (@funcao_funcionario, @salario_base, @tipo_cnh, @ativo)
            RETURNING id_funcao_funcionario;
            """, con, tx);
            Parametros(cmd, f);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        });
        return f;
    }
    public async Task AtualizarAsync(FuncoesFuncionario f)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using var cmd = new NpgsqlCommand("""
                UPDATE funcoes_funcionarios
                   SET funcao_funcionario = @funcao_funcionario,
                       salario_base = @salario_base,
                       tipo_cnh = @tipo_cnh,
                       ativo = @ativo
                 WHERE id_funcao_funcionario = @id;
                """, con, tx);
            Parametros(cmd, f);
            cmd.Parameters.AddWithValue("@id", f.IdFuncaoFuncionario);

            await cmd.ExecuteNonQueryAsync();
        });
    }

    public async Task ExcluirAsync(int id)
    {
        await using var cmd = db.CreateCommand(
            "DELETE FROM funcoes_funcionarios WHERE id_funcao_funcionario = @id");
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void Parametros(NpgsqlCommand cmd, FuncoesFuncionario f)
    {
        cmd.Parameters.AddWithValue("@funcao_funcionario", f.FuncaoFuncionario);
        cmd.Parameters.AddWithValue("@salario_base", f.SalarioBase);
        cmd.Parameters.AddWithValue("@tipo_cnh", (object?)f.TipoCnh ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ativo", (object?)f.Ativo ?? DBNull.Value);
    }

    private static FuncoesFuncionario Mapear(NpgsqlDataReader rd) => new()
    {
        IdFuncaoFuncionario = rd.GetInt32(rd.GetOrdinal("id_funcao_funcionario")),
        FuncaoFuncionario = rd.GetString(rd.GetOrdinal("funcao_funcionario")),
        SalarioBase = rd.IsDBNull(rd.GetOrdinal("salario_base")) ? 0 : rd.GetDecimal(rd.GetOrdinal("salario_base")),
        TipoCnh = rd.IsDBNull(rd.GetOrdinal("tipo_cnh")) ? null : rd.GetString(rd.GetOrdinal("tipo_cnh")),
        Ativo = rd.IsDBNull(rd.GetOrdinal("ativo")) ? null : rd.GetBoolean(rd.GetOrdinal("ativo")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = rd.IsDBNull(rd.GetOrdinal("id_usuario_ultima_alteracao")) ? null : rd.GetInt32(rd.GetOrdinal("id_usuario_ultima_alteracao"))
    };
}