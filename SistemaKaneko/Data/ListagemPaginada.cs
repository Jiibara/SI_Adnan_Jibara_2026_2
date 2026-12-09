using Npgsql;
using NpgsqlTypes;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

// Consulta paginada das listas grandes. O repositório passa o SELECT da lista (com os JOINs), a condição
// (que pode usar @termo = padrão da pesquisa ou NULL, e @desde = corte do período ou NULL), a ordenação e,
// se a tela mostrar um total em valor, a soma (expressão sobre as colunas do SELECT). Faz duas consultas:
// a contagem (e a soma) de tudo o que atende ao filtro e só as linhas da página pedida.
public static class ListagemPaginada
{
    public static async Task<ResultadoPaginado<T>> ConsultarAsync<T>(
        NpgsqlDataSource db,
        string select,
        string condicao,
        string ordem,
        ConsultaPaginada consulta,
        Func<NpgsqlDataReader, T> mapear,
        Action<NpgsqlCommand>? parametros = null,
        string? soma = null)
    {
        var tamanho = Math.Clamp(consulta.TamanhoPagina, 1, 500);

        int total;
        decimal valorSoma;

        await using (var cmd = db.CreateCommand($"""
            SELECT count(*), COALESCE(({soma ?? "0"}), 0)::numeric
              FROM ({select}
                    WHERE {condicao}) AS lista
            """))
        {
            Parametros(cmd, consulta, parametros);
            await using var rd = await cmd.ExecuteReaderAsync();
            await rd.ReadAsync();
            total = (int)rd.GetInt64(0);
            valorSoma = rd.GetDecimal(1);
        }

        // Página fora do total (ex.: o último registro da última página foi excluído): fica na última.
        var pagina = Math.Clamp(consulta.Pagina, 1, ResultadoPaginado<T>.TotalPaginasDe(total, tamanho));
        consulta.Pagina = pagina;

        var itens = new List<T>();

        if (total > 0)
        {
            await using var cmd = db.CreateCommand($"""
                {select}
                WHERE {condicao}
                ORDER BY {ordem}
                LIMIT @limite OFFSET @deslocamento
                """);
            Parametros(cmd, consulta, parametros);
            cmd.Parameters.AddWithValue("@limite", tamanho);
            cmd.Parameters.AddWithValue("@deslocamento", (pagina - 1) * tamanho);

            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
                itens.Add(mapear(rd));
        }

        return new ResultadoPaginado<T>(itens, total, pagina, tamanho, valorSoma);
    }

    private static void Parametros(NpgsqlCommand cmd, ConsultaPaginada consulta, Action<NpgsqlCommand>? parametros)
    {
        cmd.Parameters.Add(new NpgsqlParameter("@termo", NpgsqlDbType.Text) { Value = (object?)consulta.Termo ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlDbType.Date) { Value = (object?)consulta.Desde?.Date ?? DBNull.Value });
        parametros?.Invoke(cmd);
    }
}
