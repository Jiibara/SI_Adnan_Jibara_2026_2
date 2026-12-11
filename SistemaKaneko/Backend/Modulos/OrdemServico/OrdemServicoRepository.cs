using Npgsql;
using SistemaKaneko.Models;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Data;

public class OrdemServicoRepository(NpgsqlDataSource db, Banco banco)
{
    // Situação que fecha a OS: depois dela a OS é só consulta.
    // Não há coluna para isso em situacoes_os, então o critério é pelo nome da situação.
    // Ajuste aqui: páginas, lista de abertas e bloqueio de edição usam esta mesma lista.
    private static readonly string[] TermosSituacaoFechada = ["cancel", "fechad", "entreg", "finaliz", "conclu"];

    // Mesma regra em SQL (~*), para as consultas que separam abertas de fechadas.
    private static readonly string PadraoFechada = "(" + string.Join("|", TermosSituacaoFechada) + ")";

    public static bool SituacaoFechada(string? situacao) =>
        !string.IsNullOrWhiteSpace(situacao) &&
        TermosSituacaoFechada.Any(t => situacao.Contains(t, StringComparison.OrdinalIgnoreCase));

    // Só OS fechada (concluída) e não cancelada gera nota de saída / nota de serviço.
    public static bool SituacaoFaturavel(string? situacao) =>
        SituacaoFechada(situacao) &&
        !situacao!.Contains("cancel", StringComparison.OrdinalIgnoreCase);

    // Item da OS que entra na nota de saída: só produto aprovado.
    public static bool ProdutoFaturavel(ProdutosOS p) =>
        string.Equals(p.Aprovado?.Trim(), "APROVADO", StringComparison.OrdinalIgnoreCase);

    private const string SelectBase = """
        SELECT o.*,
               c.cliente       AS cliente_nome,
               a.aparelho      AS aparelho_nome,
               s.situacao_os   AS situacao_nome
          FROM ordem_servicos o
          LEFT JOIN clientes c ON c.id_cliente = o.id_cliente
          LEFT JOIN aparelhos a ON a.id_aparelho = o.id_aparelho
          LEFT JOIN situacoes_os s ON s.id_situacao_os = o.id_situacao_os
        """;

    // ───────────────────────── Consultas ─────────────────────────

    // desde: corta as OS atendidas antes dessa data (Utils/Periodo); OS ainda não fechada (ou sem data)
    // aparece sempre. null = todas.
    public async Task<IEnumerable<OrdemServicos>> ListarAsync(DateTime? desde = null)
    {
        var lista = new List<OrdemServicos>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE @desde IS NULL
               OR o.data_atendimento IS NULL
               OR o.data_atendimento >= @desde
               OR COALESCE(s.situacao_os, '') !~* @padraoFechada
            ORDER BY o.numero_os DESC
            """);
        cmd.Parameters.Add(new NpgsqlParameter("@desde", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)desde?.Date ?? DBNull.Value });
        cmd.Parameters.AddWithValue("@padraoFechada", PadraoFechada);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        await CarregarTecnicosAsync(lista);
        return lista;
    }

    // Página da lista (tela de ordens de serviço): pesquisa em número, cliente, aparelho, modelo, técnicos,
    // situação e data de atendimento; período pelo atendimento, com OS não fechada (ou sem data) sempre.
    public async Task<ResultadoPaginado<OrdemServicos>> ListarPaginaAsync(ConsultaPaginada consulta)
    {
        var pagina = await ListagemPaginada.ConsultarAsync(
            db,
            SelectBase,
            """
            (@desde IS NULL
             OR o.data_atendimento IS NULL
             OR o.data_atendimento >= @desde
             OR COALESCE(s.situacao_os, '') !~* @padraoFechada)
            AND (@termo IS NULL
                 OR concat_ws(' ', o.numero_os, c.cliente, a.aparelho, o.modelo_aparelho, s.situacao_os,
                              to_char(o.data_atendimento, 'DD/MM/YYYY')) ILIKE @termo
                 OR EXISTS (SELECT 1 FROM servicos_os so
                             WHERE so.numero_os = o.numero_os AND so.tecnico ILIKE @termo))
            """,
            "o.numero_os DESC",
            consulta,
            Mapear,
            cmd => cmd.Parameters.AddWithValue("@padraoFechada", PadraoFechada));

        await CarregarTecnicosAsync(pagina.Itens);
        return pagina;
    }

    private async Task CarregarTecnicosAsync(List<OrdemServicos> ordens)
    {
        if (ordens.Count == 0)
            return;

        var porNumero = ordens.ToDictionary(o => o.NumeroOs);

        foreach (var os in ordens)
            os.ServicoOs = [];

        await using var cmd = db.CreateCommand("""
            SELECT numero_os, tecnico
              FROM servicos_os
             WHERE numero_os = ANY(@numerosOs)
               AND NULLIF(BTRIM(tecnico), '') IS NOT NULL
             ORDER BY numero_os, tecnico
            """);
        cmd.Parameters.AddWithValue("@numerosOs", ordens.Select(o => o.NumeroOs).ToArray());

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
        {
            var numeroOs = rd.GetInt32(rd.GetOrdinal("numero_os"));
            var tecnico = rd.GetString(rd.GetOrdinal("tecnico"));

            if (porNumero.TryGetValue(numeroOs, out var os))
            {
                os.ServicoOs.Add(new ServicosOS
                {
                    NumeroOS = numeroOs,
                    Tecnico = tecnico
                });
            }
        }
    }

    public async Task<IEnumerable<OrdemServicos>> ListarPorClienteAsync(int idCliente)
    {
        var lista = new List<OrdemServicos>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE o.id_cliente = @idCliente
            ORDER BY o.numero_os DESC
            """);
        cmd.Parameters.AddWithValue("@idCliente", idCliente);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    public async Task<IEnumerable<OrdemServicos>> ListarPorSituacaoAsync(int idSituacaoOs)
    {
        var lista = new List<OrdemServicos>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE o.id_situacao_os = @idSituacaoOs
            ORDER BY o.numero_os DESC
            """);
        cmd.Parameters.AddWithValue("@idSituacaoOs", idSituacaoOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    // OS que ainda podem gerar uma nota do tipo informado: fechada (e não cancelada),
    // com itens desse tipo (serviços, ou produtos aprovados) e sem nota ativa desse tipo.
    public async Task<List<OsFaturavel>> ListarFaturaveisAsync(string tipoNota)
    {
        var tabelaItens = tipoNota == TiposNotaSaida.Servico
            ? "servicos_os i WHERE i.numero_os = o.numero_os"
            : "produtos_os i WHERE i.numero_os = o.numero_os AND upper(btrim(i.aprovado)) = 'APROVADO'";

        var lista = new List<OsFaturavel>();

        await using var cmd = db.CreateCommand($"""
            SELECT o.numero_os, o.data_atendimento, o.id_cliente,
                   c.cliente AS cliente_nome, s.situacao_os AS situacao_nome,
                   (SELECT coalesce(sum(coalesce(i.quantidade, 0) * (coalesce(i.vlr_unit, 0) - i.desconto_valor)), 0)
                      FROM {tabelaItens}) AS valor_itens
              FROM ordem_servicos o
              LEFT JOIN clientes c ON c.id_cliente = o.id_cliente
              LEFT JOIN situacoes_os s ON s.id_situacao_os = o.id_situacao_os
             WHERE o.id_cliente IS NOT NULL
               AND EXISTS (SELECT 1 FROM {tabelaItens})
               AND NOT EXISTS (SELECT 1
                                 FROM notas_saida n
                                WHERE n.numero_os = o.numero_os
                                  AND n.tipo_nota = @tipoNota
                                  AND n.situacao <> 'CANCELADA')
             ORDER BY o.numero_os DESC
            """);
        cmd.Parameters.AddWithValue("@tipoNota", tipoNota);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
        {
            var situacao = Str(rd, "situacao_nome");

            if (!SituacaoFaturavel(situacao))
                continue;

            lista.Add(new OsFaturavel(
                rd.GetInt32(rd.GetOrdinal("numero_os")),
                Val<DateOnly>(rd, "data_atendimento"),
                rd.GetInt32(rd.GetOrdinal("id_cliente")),
                Str(rd, "cliente_nome") ?? "",
                situacao ?? "",
                rd.GetDecimal(rd.GetOrdinal("valor_itens"))));
        }

        return lista;
    }

    public async Task<OrdemServicos?> ObterAsync(int numeroOs)
    {
        OrdemServicos os;

        await using (var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE o.numero_os = @numeroOs
            """))
        {
            cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
            await using var rd = await cmd.ExecuteReaderAsync();

            if (!await rd.ReadAsync())
                return null;

            os = Mapear(rd);
        }

        os.ServicoOs = await ListarServicosAsync(numeroOs);
        os.DefeitoOs = await ListarDefeitosAsync(numeroOs);
        os.ProdutoOs = await ListarProdutosAsync(numeroOs);
        os.EquipamentoOs = await ListarEquipamentosAsync(numeroOs);
        os.ProcedimentosOs = await ListarProcedimentosAsync(numeroOs);
        return os;
    }

    // Telefone e endereço montado (logradouro, endereço, número, complemento e bairro) do cliente.
    public async Task<ContatoCliente?> ObterContatoClienteAsync(int idCliente)
    {
        await using var cmd = db.CreateCommand("""
        SELECT fone, logradouro, numero, complemento, bairro
          FROM clientes
         WHERE id_cliente = @idCliente
        """);

        cmd.Parameters.AddWithValue("@idCliente", idCliente);

        await using var rd = await cmd.ExecuteReaderAsync();

        if (!await rd.ReadAsync())
            return null;

        var telefone = Txt(rd, 0) ?? "";
        var rua = Juntar(" ", Txt(rd, 1), Txt(rd, 2));
        var endereco = Juntar(" - ", rua, Txt(rd, 3), Txt(rd, 4));

        return new ContatoCliente(telefone, endereco);
    }

    private static string? Txt(NpgsqlDataReader rd, int i) =>
        rd.IsDBNull(i) ? null : Convert.ToString(rd.GetValue(i));

    private static string Juntar(string separador, params string?[] partes) =>
        string.Join(separador, partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

    // OS em andamento: situação diferente de cancelada, entregue, finalizada ou concluída.
    // (Não há coluna de "situação final" em situacoes_os, então o critério é pelo nome.)
    public async Task<IEnumerable<OrdemServicos>> ListarAbertasAsync()
    {
        var lista = new List<OrdemServicos>();

        await using var cmd = db.CreateCommand($"""
            {SelectBase}
            WHERE COALESCE(s.situacao_os, '') !~* @padraoFechada
            ORDER BY o.numero_os DESC
            """);
        cmd.Parameters.AddWithValue("@padraoFechada", PadraoFechada);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(Mapear(rd));

        return lista;
    }

    // Modelos já registrados em OS (sugestão no campo Modelo). idAparelho = 0 traz de todos os aparelhos.
    public async Task<IEnumerable<string>> ListarModelosAsync(int idAparelho)
    {
        var lista = new List<string>();

        await using var cmd = db.CreateCommand("""
            SELECT DISTINCT UPPER(TRIM(modelo_aparelho)) AS modelo
              FROM ordem_servicos
             WHERE modelo_aparelho IS NOT NULL
               AND TRIM(modelo_aparelho) <> ''
               AND (@idAparelho = 0 OR id_aparelho = @idAparelho)
             ORDER BY modelo
             LIMIT 100
            """);
        cmd.Parameters.AddWithValue("@idAparelho", idAparelho);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(rd.GetString(0));

        return lista;
    }

    // Funcionário vinculado ao usuário (usuarios.id_funcionario). 0 quando não há vínculo.
    public async Task<int> ObterIdFuncionarioDoUsuarioAsync(int idUsuario)
    {
        await using var cmd = db.CreateCommand("""
            SELECT id_funcionario
              FROM usuarios
             WHERE id_usuario = @idUsuario
            """);
        cmd.Parameters.AddWithValue("@idUsuario", idUsuario);

        var resultado = await cmd.ExecuteScalarAsync();

        return resultado is null or DBNull ? 0 : Convert.ToInt32(resultado);
    }

    // ───────────────────────── Escrita ─────────────────────────

    public async Task<OrdemServicos> InserirAsync(OrdemServicos body)
    {
        ValidarDatas(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            await using (var cmd = new NpgsqlCommand("""
                INSERT INTO ordem_servicos
                    (data_atendimento, data_inicio_servico, solicitante, acessorio,
                     anotacoes, observacoes, entregue_para, data_hora_fim,
                     serie, modelo_aparelho, tem_garantia, voltagem,
                     sistema_operacional, versao_office, office_ativo, bios,
                     tem_lacres, equipamento_liga, senha, id_cliente, id_aparelho,
                     id_situacao_os, tipo_os, ativo, id_usuario_ultima_alteracao,
                     id_funcionario, nota_original, valor)
                VALUES
                    (@dataAtendimento, @dataInicioServico, @solicitante, @acessorio,
                     @anotacoes, @observacoes, @entreguePara, @dataHoraFim,
                     @serie, @modeloAparelho, @temGarantia, @voltagem,
                     @sistemaOperacional, @versaoOffice, @officeAtivo, @bios,
                     @temLacres, @equipamentoLiga, @senha, @idCliente, @idAparelho,
                     @idSituacaoOs, @tipoOs, @ativo, @idUsuario,
                     @idFuncionario, @notaOriginal, @valor)
                RETURNING numero_os;
                """, con, tx))
            {
                Parametros(cmd, body);
                body.NumeroOs = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await InserirFilhosAsync(con, tx, body);

            // Procedimentos sugeridos dos defeitos reclamados entram no checklist da OS.
            await DefeitosRepository.IncluirProcedimentosNaOsAsync(con, tx, body.NumeroOs);
        });

        return body;
    }

    public async Task AtualizarAsync(OrdemServicos body)
    {
        ValidarDatas(body);

        await banco.TransacaoAsync(async (con, tx) =>
        {
            var situacaoAtual = await TravarSituacaoAsync(con, tx, body.NumeroOs);

            if (SituacaoFechada(situacaoAtual))
                throw new InvalidOperationException("OS fechada: não pode ser alterada.");

            await using (var cmd = new NpgsqlCommand("""
                UPDATE ordem_servicos
                   SET data_atendimento = @dataAtendimento,
                       data_inicio_servico = @dataInicioServico,
                       solicitante = @solicitante,
                       acessorio = @acessorio,
                       anotacoes = @anotacoes,
                       observacoes = @observacoes,
                       entregue_para = @entreguePara,
                       data_hora_fim = @dataHoraFim,
                       serie = @serie,
                       modelo_aparelho = @modeloAparelho,
                       tem_garantia = @temGarantia,
                       voltagem = @voltagem,
                       sistema_operacional = @sistemaOperacional,
                       versao_office = @versaoOffice,
                       office_ativo = @officeAtivo,
                       bios = @bios,
                       tem_lacres = @temLacres,
                       equipamento_liga = @equipamentoLiga,
                       senha = @senha,
                       id_cliente = @idCliente,
                       id_aparelho = @idAparelho,
                       id_situacao_os = @idSituacaoOs,
                       tipo_os = @tipoOs,
                       ativo = @ativo,
                       id_usuario_ultima_alteracao = @idUsuario,
                       id_funcionario = @idFuncionario,
                       nota_original = @notaOriginal,
                       valor = @valor
                 WHERE numero_os = @numeroOs;
                """, con, tx))
            {
                Parametros(cmd, body);
                cmd.Parameters.AddWithValue("@numeroOs", body.NumeroOs);

                if (await cmd.ExecuteNonQueryAsync() == 0)
                    throw new KeyNotFoundException("Ordem de serviço não encontrada.");
            }

            await ExcluirFilhosAsync(con, tx, body.NumeroOs);
            await InserirFilhosAsync(con, tx, body);
        });
    }

    public async Task ExcluirAsync(int numeroOs)
    {
        await banco.TransacaoAsync(async (con, tx) =>
        {
            await ExcluirFilhosAsync(con, tx, numeroOs);

            await using var cmd = new NpgsqlCommand("""
                DELETE FROM ordem_servicos
                 WHERE numero_os = @numeroOs;
                """, con, tx);
            cmd.Parameters.AddWithValue("@numeroOs", numeroOs);

            if (await cmd.ExecuteNonQueryAsync() == 0)
                throw new KeyNotFoundException("Ordem de serviço não encontrada.");
        });
    }

    // ───────────────────────── Listagem dos filhos ─────────────────────────

    private async Task<List<ServicosOS>> ListarServicosAsync(int numeroOs)
    {
        var lista = new List<ServicosOS>();

        await using var cmd = db.CreateCommand("""
            SELECT so.*, s.servico
              FROM servicos_os so
              LEFT JOIN servicos s ON s.id_servico = so.id_servico
             WHERE so.numero_os = @numeroOs
             ORDER BY so.id_servico ASC
            """);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearServico(rd));

        return lista;
    }

    private async Task<List<DefeitosOS>> ListarDefeitosAsync(int numeroOs)
    {
        var lista = new List<DefeitosOS>();

        await using var cmd = db.CreateCommand("""
            SELECT dos.*, d.defeito
              FROM defeitos_os dos
              LEFT JOIN defeitos d ON d.id_defeito = dos.id_defeito
             WHERE dos.numero_os = @numeroOs
             ORDER BY dos.id_defeito ASC
            """);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearDefeito(rd));

        return lista;
    }

    private async Task<List<ProdutosOS>> ListarProdutosAsync(int numeroOs)
    {
        var lista = new List<ProdutosOS>();

        await using var cmd = db.CreateCommand("""
            SELECT po.*, p.produto, p.unidade
              FROM produtos_os po
              LEFT JOIN produtos p ON p.id_produto = po.id_produto
             WHERE po.numero_os = @numeroOs
             ORDER BY po.id_produto ASC
            """);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearProduto(rd));

        return lista;
    }

    private async Task<List<EquipamentosOS>> ListarEquipamentosAsync(int numeroOs)
    {
        var lista = new List<EquipamentosOS>();

        await using var cmd = db.CreateCommand("""
            SELECT eo.*, p.produto, p.unidade, p.id_categoria_produto
              FROM equipamentos_os eo
              LEFT JOIN produtos p ON p.id_produto = eo.id_produto
             WHERE eo.numero_os = @numeroOs
             ORDER BY eo.id_produto ASC
            """);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearEquipamento(rd));

        return lista;
    }

    private async Task<List<ProcedimentosOS>> ListarProcedimentosAsync(int numeroOs)
    {
        var lista = new List<ProcedimentosOS>();

        await using var cmd = db.CreateCommand("""
            SELECT po.*, p.procedimento AS procedimento_nome
              FROM procedimentos_os po
              LEFT JOIN procedimentos p ON p.id_procedimento = po.id_procedimento
             WHERE po.numero_os = @numeroOs
             ORDER BY po.id_procedimento ASC
            """);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            lista.Add(MapearProcedimento(rd));

        return lista;
    }

    // ───────────────────────── Inserção / exclusão dos filhos ─────────────────────────

    // Trava a linha da OS até o fim da transação e devolve o nome da situação atual.
    private static async Task<string?> TravarSituacaoAsync(
        NpgsqlConnection con, NpgsqlTransaction tx, int numeroOs)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT s.situacao_os
              FROM ordem_servicos o
              LEFT JOIN situacoes_os s ON s.id_situacao_os = o.id_situacao_os
             WHERE o.numero_os = @numeroOs
               FOR UPDATE OF o
            """, con, tx);
        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);

        await using var rd = await cmd.ExecuteReaderAsync();

        if (!await rd.ReadAsync())
            throw new KeyNotFoundException("Ordem de serviço não encontrada.");

        return rd.IsDBNull(0) ? null : rd.GetString(0);
    }

    private static async Task InserirFilhosAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        OrdemServicos os)
    {
        foreach (var item in os.ServicoOs)
            await InserirServicoAsync(con, tx, os.NumeroOs, item);

        foreach (var item in os.DefeitoOs)
            await InserirDefeitoAsync(con, tx, os.NumeroOs, item);

        foreach (var item in os.ProdutoOs)
            await InserirProdutoAsync(con, tx, os.NumeroOs, item);

        foreach (var item in os.EquipamentoOs)
            await InserirEquipamentoAsync(con, tx, os.NumeroOs, item);

        foreach (var item in os.ProcedimentosOs)
            await InserirProcedimentoAsync(con, tx, os.NumeroOs, item);
    }

    private static async Task ExcluirFilhosAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs)
    {
        foreach (var tabela in new[] { "servicos_os", "defeitos_os", "produtos_os", "equipamentos_os", "procedimentos_os" })
        {
            await using var del = new NpgsqlCommand(
                $"DELETE FROM {tabela} WHERE numero_os = @numeroOs;", con, tx);
            del.Parameters.AddWithValue("@numeroOs", numeroOs);
            await del.ExecuteNonQueryAsync();
        }
    }

    private static async Task InserirServicoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs,
        ServicosOS item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO servicos_os
                (numero_os, id_servico, quantidade, vlr_unit, tecnico,

                 desconto_percentual, desconto_valor, id_funcionario)
            VALUES
                (@numeroOs, @idServico, @quantidade, @vlrUnit, @tecnico,
                
                 @descontoPercentual, @descontoValor, @idFuncionario);
            """, con, tx);

        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        cmd.Parameters.AddWithValue("@idServico", item.IdServico);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@vlrUnit", (object?)item.ValorUnitario ?? DBNull.Value);
        // Coluna "tecnico": varchar(30) (guarda usuarios.usuario).
        cmd.Parameters.AddWithValue("@tecnico", Nulo(item.Tecnico));
        cmd.Parameters.AddWithValue("@descontoPercentual", item.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", item.DescontoValor);
        cmd.Parameters.AddWithValue("@idFuncionario", Nulo(item.IdFuncionario));

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirDefeitoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs,
        DefeitosOS item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO defeitos_os (numero_os, id_defeito)
            VALUES (@numeroOs, @idDefeito);
            """, con, tx);

        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        cmd.Parameters.AddWithValue("@idDefeito", item.IdDefeito);

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirProdutoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs,
        ProdutosOS item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO produtos_os
                (numero_os, id_produto, quantidade, vlr_unit, aprovado,
                 desconto_percentual, desconto_valor)
            VALUES
                (@numeroOs, @idProduto, @quantidade, @vlrUnit, @aprovado,
                 @descontoPercentual, @descontoValor);
            """, con, tx);

        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        cmd.Parameters.AddWithValue("@idProduto", item.IdProduto);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@vlrUnit", item.ValorUnitario);
        cmd.Parameters.AddWithValue("@aprovado", Nulo(item.Aprovado));
        cmd.Parameters.AddWithValue("@descontoPercentual", item.DescontoPercentual);
        cmd.Parameters.AddWithValue("@descontoValor", item.DescontoValor);

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirEquipamentoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs,
        EquipamentosOS item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO equipamentos_os
                (numero_os, id_produto, quantidade, observacao)
            VALUES
                (@numeroOs, @idProduto, @quantidade, @observacao);
            """, con, tx);

        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        cmd.Parameters.AddWithValue("@idProduto", item.IdProduto);
        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
        cmd.Parameters.AddWithValue("@observacao", Nulo(item.Observacao));

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InserirProcedimentoAsync(
        NpgsqlConnection con,
        NpgsqlTransaction tx,
        int numeroOs,
        ProcedimentosOS item)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO procedimentos_os
                (numero_os, id_procedimento, hora_fim, posicao, checagem, observacao)
            VALUES
                (@numeroOs, @idProcedimento, @horaFim, @posicao, @checagem, @observacao);
            """, con, tx);

        cmd.Parameters.AddWithValue("@numeroOs", numeroOs);
        cmd.Parameters.AddWithValue("@idProcedimento", item.IdProcedimento);
        cmd.Parameters.AddWithValue("@horaFim", Nulo(item.HoraFim));
        cmd.Parameters.AddWithValue("@posicao", Nulo(item.Posicao));
        cmd.Parameters.AddWithValue("@checagem", item.Checagem);
        cmd.Parameters.AddWithValue("@observacao", Nulo(item.Observacao));

        await cmd.ExecuteNonQueryAsync();
    }

    // ───────────────────────── Validação / parâmetros ─────────────────────────

    private static void ValidarDatas(OrdemServicos os)
    {
        if (os.DataAtendimento != default &&
            os.DataInicioServico != default &&
            os.DataInicioServico < os.DataAtendimento)
        {
            throw new InvalidOperationException(
                "A data de início do serviço não pode ser anterior à data de atendimento.");
        }

        if (os.DataHoraFim != default &&
            os.DataInicioServico != default &&
            DateOnly.FromDateTime(os.DataHoraFim) < os.DataInicioServico)
        {
            throw new InvalidOperationException(
                "A data de término não pode ser anterior à data de início do serviço.");
        }
    }

    private static void Parametros(NpgsqlCommand cmd, OrdemServicos o)
    {
        cmd.Parameters.AddWithValue("@dataAtendimento", Nulo(o.DataAtendimento));
        cmd.Parameters.AddWithValue("@dataInicioServico", Nulo(o.DataInicioServico));
        cmd.Parameters.AddWithValue("@solicitante", Nulo(o.Solicitante));
        cmd.Parameters.AddWithValue("@acessorio", Nulo(o.Acessorio));
        cmd.Parameters.AddWithValue("@anotacoes", Nulo(o.Anotacao));
        cmd.Parameters.AddWithValue("@observacoes", Nulo(o.Observacao));
        cmd.Parameters.AddWithValue("@entreguePara", Nulo(o.EntreguePara));
        cmd.Parameters.AddWithValue("@dataHoraFim", Nulo(o.DataHoraFim));
        cmd.Parameters.AddWithValue("@serie", Nulo(o.Serie));
        cmd.Parameters.AddWithValue("@modeloAparelho", Nulo(o.ModeloAparelho));
        cmd.Parameters.AddWithValue("@temGarantia", o.TemGaratntia);
        cmd.Parameters.AddWithValue("@voltagem", Nulo(o.Voltagem));
        cmd.Parameters.AddWithValue("@sistemaOperacional", Nulo(o.SistemaOperacional));
        cmd.Parameters.AddWithValue("@versaoOffice", Nulo(o.VersaoOffice));
        cmd.Parameters.AddWithValue("@officeAtivo", o.OfficeAtivo);
        cmd.Parameters.AddWithValue("@bios", Nulo(o.Bios));
        cmd.Parameters.AddWithValue("@temLacres", o.TemLacres);
        cmd.Parameters.AddWithValue("@equipamentoLiga", o.EquipamentoLiga);
        cmd.Parameters.AddWithValue("@senha", Nulo(o.Senha));
        cmd.Parameters.AddWithValue("@idCliente", Nulo(o.IdCliente));
        cmd.Parameters.AddWithValue("@idAparelho", Nulo(o.IdAparelho));
        cmd.Parameters.AddWithValue("@idSituacaoOs", Nulo(o.IdSituacaoOS));
        cmd.Parameters.AddWithValue("@tipoOs", Nulo(o.TipoOs));
        cmd.Parameters.AddWithValue("@ativo", o.Ativo);
        cmd.Parameters.AddWithValue("@idUsuario", (object?)o.IdUsuarioUltimaAlteracao ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@idFuncionario", Nulo(o.IdFuncionario));
        cmd.Parameters.AddWithValue("@notaOriginal", Nulo(o.NotaOriginal));
        cmd.Parameters.AddWithValue("@valor", o.Valor);
    }

    // Converte valores "vazios" do model (default / 0 / "") em NULL no banco.
    private static object Nulo(string? v) => string.IsNullOrWhiteSpace(v) ? DBNull.Value : v;
    private static object Nulo(int v) => v == 0 ? DBNull.Value : v;
    private static object Nulo(DateOnly v) => v == default ? DBNull.Value : v;
    private static object Nulo(DateTime v) => v == default ? DBNull.Value : v;

    // ───────────────────────── Mapeamento ─────────────────────────

    private static string? Str(NpgsqlDataReader rd, string col)
    {
        var i = rd.GetOrdinal(col);
        return rd.IsDBNull(i) ? null : rd.GetString(i);
    }

    private static T? Val<T>(NpgsqlDataReader rd, string col) where T : struct
    {
        var i = rd.GetOrdinal(col);
        return rd.IsDBNull(i) ? null : rd.GetFieldValue<T>(i);
    }

    private static OrdemServicos Mapear(NpgsqlDataReader rd) => new()
    {
        NumeroOs = rd.GetInt32(rd.GetOrdinal("numero_os")),
        DataAtendimento = Val<DateOnly>(rd, "data_atendimento") ?? default,
        DataInicioServico = Val<DateOnly>(rd, "data_inicio_servico") ?? default,
        Solicitante = Str(rd, "solicitante") ?? "",
        Acessorio = Str(rd, "acessorio") ?? "",
        Anotacao = Str(rd, "anotacoes") ?? "",
        Observacao = Str(rd, "observacoes") ?? "",
        EntreguePara = Str(rd, "entregue_para") ?? "",
        DataHoraFim = Val<DateTime>(rd, "data_hora_fim") ?? default,
        Serie = Str(rd, "serie") ?? "",
        ModeloAparelho = Str(rd, "modelo_aparelho") ?? "",
        TemGaratntia = rd.GetBoolean(rd.GetOrdinal("tem_garantia")),
        Voltagem = Str(rd, "voltagem") ?? "",
        SistemaOperacional = Str(rd, "sistema_operacional") ?? "",
        VersaoOffice = Str(rd, "versao_office") ?? "",
        OfficeAtivo = rd.GetBoolean(rd.GetOrdinal("office_ativo")),
        Bios = Str(rd, "bios") ?? "",
        TemLacres = rd.GetBoolean(rd.GetOrdinal("tem_lacres")),
        EquipamentoLiga = rd.GetBoolean(rd.GetOrdinal("equipamento_liga")),
        Senha = Str(rd, "senha") ?? "",
        IdCliente = Val<int>(rd, "id_cliente") ?? 0,
        IdAparelho = Val<int>(rd, "id_aparelho") ?? 0,
        IdSituacaoOS = Val<int>(rd, "id_situacao_os") ?? 0,
        TipoOs = Str(rd, "tipo_os") ?? "",
        Ativo = Val<bool>(rd, "ativo") ?? false,
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = Val<DateTime>(rd, "data_ultima_alteracao") ?? default,
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao"),
        IdFuncionario = Val<int>(rd, "id_funcionario") ?? 0,
        NotaOriginal = Str(rd, "nota_original") ?? "",
        Valor = Val<decimal>(rd, "valor") ?? 0,
        Cliente = rd.IsDBNull(rd.GetOrdinal("id_cliente")) ? null : new Clientes
        {
            IdCliente = rd.GetInt32(rd.GetOrdinal("id_cliente")),
            Cliente = Str(rd, "cliente_nome") ?? ""
        },
        Aparelho = rd.IsDBNull(rd.GetOrdinal("id_aparelho")) ? null : new Aparelhos
        {
            IdAparelho = rd.GetInt32(rd.GetOrdinal("id_aparelho")),
            Aparelho = Str(rd, "aparelho_nome") ?? ""
        },
        SituacaoOs = rd.IsDBNull(rd.GetOrdinal("id_situacao_os")) ? null : new SituacoesOS
        {
            IdSituacaoOs = rd.GetInt32(rd.GetOrdinal("id_situacao_os")),
            SituacaoOs = Str(rd, "situacao_nome") ?? ""
        }
    };

    private static ServicosOS MapearServico(NpgsqlDataReader rd) => new()
    {
        NumeroOS = rd.GetInt32(rd.GetOrdinal("numero_os")),
        IdServico = rd.GetInt32(rd.GetOrdinal("id_servico")),
        Quantidade = Val<int>(rd, "quantidade") ?? 0,
        ValorUnitario = Val<decimal>(rd, "vlr_unit"),
        Tecnico = Str(rd, "tecnico") ?? "",
        //HoraFim = Val<DateTime>(rd, "hora_fim") ?? default,
        //Checagem = rd.GetBoolean(rd.GetOrdinal("checagem")),
        //Posicao = Str(rd, "posicao") ?? "",
        //Observacao = Str(rd, "observacao") ?? "",
        DescontoPercentual = Val<decimal>(rd, "desconto_percentual") ?? 0,
        DescontoValor = Val<decimal>(rd, "desconto_valor") ?? 0,
        IdFuncionario = Val<int>(rd, "id_funcionario") ?? 0,
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao"),
        Servicos = new Servicos
        {
            IdServico = rd.GetInt32(rd.GetOrdinal("id_servico")),
            Servico = Str(rd, "servico") ?? ""
        }
    };

    private static DefeitosOS MapearDefeito(NpgsqlDataReader rd) => new()
    {
        NumeroOs = rd.GetInt32(rd.GetOrdinal("numero_os")),
        IdDefeito = rd.GetInt32(rd.GetOrdinal("id_defeito")),
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao"),
        Defeito = new Defeitos
        {
            IdDefeito = rd.GetInt32(rd.GetOrdinal("id_defeito")),
            Defeito = Str(rd, "defeito") ?? ""
        }
    };

    private static ProdutosOS MapearProduto(NpgsqlDataReader rd) => new()
    {
        NumeroOs = rd.GetInt32(rd.GetOrdinal("numero_os")),
        IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
        Quantidade = Val<int>(rd, "quantidade") ?? 0,
        ValorUnitario = Val<decimal>(rd, "vlr_unit") ?? 0,
        Aprovado = Str(rd, "aprovado") ?? "",
        DescontoPercentual = Val<decimal>(rd, "desconto_percentual") ?? 0,
        DescontoValor = Val<decimal>(rd, "desconto_valor") ?? 0,
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao"),
        Produto = new Produtos
        {
            IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
            Produto = Str(rd, "produto") ?? "",
            Unidade = Str(rd, "unidade") ?? ""
        }
    };

    private static EquipamentosOS MapearEquipamento(NpgsqlDataReader rd) => new()
    {
        NumeroOs = rd.GetInt32(rd.GetOrdinal("numero_os")),
        IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
        Quantidade = Val<int>(rd, "quantidade") ?? 0,
        Observacao = Str(rd, "observacao") ?? "",
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao"),
        Produto = new Produtos
        {
            IdProduto = rd.GetInt32(rd.GetOrdinal("id_produto")),
            Produto = Str(rd, "produto") ?? "",
            Unidade = Str(rd, "unidade") ?? "",
            IdCategoriaProduto = Val<int>(rd, "id_categoria_produto") ?? 0
        }
    };

    private static ProcedimentosOS MapearProcedimento(NpgsqlDataReader rd) => new()
    {
        NumeroOS = rd.GetInt32(rd.GetOrdinal("numero_os")),
        IdProcedimento = rd.GetInt32(rd.GetOrdinal("id_procedimento")),
        Procedimentos = new Procedimentos
        {
            IdProcedimento = rd.GetInt32(rd.GetOrdinal("id_procedimento")),
            Procedimento = Str(rd, "procedimento_nome") ?? ""
        },
        HoraFim = Val<DateTime>(rd, "hora_fim") ?? default,
        Posicao = Str(rd, "posicao") ?? "",
        Checagem = rd.GetBoolean(rd.GetOrdinal("checagem")),
        Observacao = Str(rd, "observacao") ?? "",
        DataCriacao = rd.GetDateTime(rd.GetOrdinal("data_criacao")),
        DataUltimaAlteracao = rd.GetDateTime(rd.GetOrdinal("data_ultima_alteracao")),
        IdUsuarioUltimaAlteracao = Val<int>(rd, "id_usuario_ultima_alteracao")
    };
}

public record ContatoCliente(string Fone, string Endereco);

// OS que pode gerar nota: resumo usado pela consulta de faturamento (OsFaturamentoLookup).
public record OsFaturavel(int NumeroOs, DateOnly? DataAtendimento, int IdCliente, string Cliente, string Situacao, decimal Valor);