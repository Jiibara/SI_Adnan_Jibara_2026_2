-- Gera o dicionário de dados (Markdown) a partir do próprio banco: colunas, tipos, nulidade, padrões,
-- chaves primárias/estrangeiras e índices únicos. As descrições ficam nas listas abaixo.
--
-- Como gerar (num banco montado pelas migrações de Backend/Migracoes/, ex.: kerp_teste):
--   psql -h 127.0.0.1 -p 5432 -U adminkerp -d kerp_teste -X -q -t -A -f scripts/dicionario-de-dados.sql -o ../docs/especificacao/07-dicionario-de-dados.md
--
-- Tabela nova: acrescente a descrição em "descricao_tabela" (e, se precisar, colunas em "descricao_coluna").

WITH descricao_tabela (tabela, grupo, ordem, descricao) AS (
    VALUES
    ('paises', 'Localização', 1, 'Países.'),
    ('estados', 'Localização', 2, 'Estados (UF) de cada país.'),
    ('cidades', 'Localização', 3, 'Cidades de cada estado.'),
    ('clientes', 'Pessoas', 10, 'Clientes (pessoa física ou jurídica) atendidos pela assistência.'),
    ('fornecedores', 'Pessoas', 11, 'Fornecedores de produtos e serviços.'),
    ('transportadores', 'Pessoas', 12, 'Transportadoras usadas nas notas fiscais.'),
    ('veiculos', 'Pessoas', 13, 'Veículos das transportadoras.'),
    ('funcoes_funcionarios', 'Pessoas', 14, 'Funções (cargos) dos funcionários.'),
    ('funcionarios', 'Pessoas', 15, 'Funcionários da loja (atendentes, técnicos...).'),
    ('marcas', 'Produtos e serviços', 20, 'Marcas de produtos e de aparelhos.'),
    ('modelos', 'Produtos e serviços', 21, 'Modelos de aparelhos, por marca.'),
    ('categorias_produtos', 'Produtos e serviços', 22, 'Categorias de produtos.'),
    ('produtos', 'Produtos e serviços', 23, 'Produtos (peças e acessórios) com saldo em estoque e custo médio.'),
    ('categorias_servicos', 'Produtos e serviços', 24, 'Categorias de serviços.'),
    ('servicos', 'Produtos e serviços', 25, 'Serviços prestados, com valor padrão.'),
    ('procedimentos', 'Produtos e serviços', 26, 'Procedimentos técnicos executados na OS.'),
    ('formas_pagamentos', 'Pagamento', 30, 'Formas de pagamento (dinheiro, PIX, boleto...).'),
    ('condicoes_pagamentos', 'Pagamento', 31, 'Condições de pagamento (à vista, 30/60/90...), com juros, multa e desconto.'),
    ('parcelas', 'Pagamento', 32, 'Parcelas de cada condição de pagamento: percentual, dias e forma.'),
    ('aparelhos', 'Ordem de serviço', 40, 'Tipos de aparelho recebidos (notebook, desktop, monitor...).'),
    ('tipos_defeitos', 'Ordem de serviço', 41, 'Tipos de defeito (hardware, software, energia...).'),
    ('defeitos', 'Ordem de serviço', 42, 'Defeitos relatados pelo cliente, por tipo.'),
    ('situacoes_os', 'Ordem de serviço', 43, 'Situações da OS. O nome define se a OS está aberta, fechada ou cancelada.'),
    ('ordem_servicos', 'Ordem de serviço', 44, 'Ordem de serviço: abertura (atendimento) e parte técnica.'),
    ('defeitos_os', 'Ordem de serviço', 45, 'Defeitos relatados em cada OS.'),
    ('servicos_os', 'Ordem de serviço', 46, 'Serviços executados em cada OS.'),
    ('produtos_os', 'Ordem de serviço', 47, 'Peças usadas em cada OS (com aprovação do cliente).'),
    ('procedimentos_os', 'Ordem de serviço', 48, 'Procedimentos executados em cada OS.'),
    ('equipamentos_os', 'Ordem de serviço', 49, 'Componentes do equipamento registrados na OS (processador, memória...).'),
    ('compras', 'Compras e fiscal', 50, 'Pedidos de compra a fornecedores.'),
    ('produtos_compras', 'Compras e fiscal', 51, 'Itens de cada pedido de compra.'),
    ('notas_entrada', 'Compras e fiscal', 52, 'Notas fiscais de entrada (compra). Confirmar soma estoque e gera contas a pagar.'),
    ('produtos_nf_entrada', 'Compras e fiscal', 53, 'Itens da nota de entrada, com rateio de frete/seguro/outras e custo final.'),
    ('notas_saida', 'Compras e fiscal', 54, 'Notas de saída (produtos) e notas de serviço. Confirmar gera contas a receber.'),
    ('produtos_nf_saida', 'Compras e fiscal', 55, 'Itens de produto da nota de saída (baixam o estoque).'),
    ('servicos_nf_saida', 'Compras e fiscal', 56, 'Itens de serviço da nota de serviço (não mexem no estoque).'),
    ('nfes', 'Compras e fiscal', 57, 'Dados de NF-e (estrutura reservada para importação de XML; ainda sem uso).'),
    ('prod_nfes', 'Compras e fiscal', 58, 'Itens de NF-e (estrutura reservada; ainda sem uso).'),
    ('movimentos_estoque_entrada', 'Estoque', 60, 'Entradas de estoque geradas pelas notas de entrada, com saldo e custo médio antes/depois.'),
    ('movimentos_estoque_saida', 'Estoque', 61, 'Saídas de estoque geradas pelas notas de saída.'),
    ('movimento_estoque', 'Estoque', 62, 'View: união das entradas e saídas, com a coluna tipo.'),
    ('contas_pagar', 'Financeiro', 70, 'Parcelas a pagar geradas pela confirmação da nota de entrada.'),
    ('contas_pagar_avulsa', 'Financeiro', 71, 'Contas a pagar sem nota de entrada (despesas avulsas).'),
    ('contas_receber', 'Financeiro', 72, 'Parcelas a receber geradas pela confirmação da nota de saída/serviço.'),
    ('usuarios', 'Segurança', 80, 'Usuários do sistema. Senha guardada como hash BCrypt; login e e-mail em minúsculas.'),
    ('modulos', 'Segurança', 81, 'Módulos (telas) com permissão. Preenchida pelo sistema ao iniciar.'),
    ('permissoes_usuarios', 'Segurança', 82, 'Permissões de cada usuário em cada módulo.'),
    ('historico_permissoes', 'Segurança', 83, 'Histórico (somente inclusão) das alterações de usuários e permissões.'),
    ('schemaversions', 'Controle do banco', 90, 'Migrações aplicadas (DbUp): uma linha por script de Migracoes/, com a data em que rodou. Mantida pelo comando "migrar", não pela aplicação.')
),
descricao_coluna (tabela, coluna, descricao) AS (
    VALUES
    ('produtos', 'saldo', 'Quantidade em estoque. Só é alterada pela confirmação/cancelamento de notas.'),
    ('produtos', 'custo_medio', 'Custo médio ponderado. Recalculado a cada entrada.'),
    ('produtos', 'preco_compra', 'Preço de compra de referência.'),
    ('produtos', 'preco_venda', 'Preço de venda sugerido.'),
    ('produtos', 'unidade', 'Unidade de medida (UN, CX...).'),
    ('parcelas', 'percentual', 'Percentual do total da nota nesta parcela (a soma das parcelas é 100%).'),
    ('parcelas', 'dias', 'Dias após a emissão da nota para o vencimento.'),
    ('condicoes_pagamentos', 'numero_parcela', 'Quantidade de parcelas.'),
    ('condicoes_pagamentos', 'percentual_juro', 'Juros ao mês (%) em caso de atraso, proporcionais aos dias (calculados automaticamente ao pagar ou receber a parcela).'),
    ('condicoes_pagamentos', 'percentual_multa', 'Multa (%) em caso de atraso.'),
    ('condicoes_pagamentos', 'percentual_desconto', 'Desconto (%) para pagamento até o vencimento.'),
    ('funcoes_funcionarios', 'funcao_funcionario', 'Nome.'),
    ('categorias_produtos', 'categoria_produto', 'Nome.'),
    ('categorias_servicos', 'categoria_servico', 'Nome.'),
    ('tipos_defeitos', 'tipo_defeito', 'Nome.'),
    ('formas_pagamentos', 'forma_pagamento', 'Nome.'),
    ('compras', 'numero_compra', 'Número do pedido de compra.'),
    ('compras', 'situacao', 'ABERTA, PENDENTE, PARCIAL, RECEBIDA ou CANCELADA.'),
    ('ordem_servicos', 'senha', 'Senha do equipamento informada pelo cliente.'),
    ('servicos', 'valor', 'Valor padrão do serviço.'),
    ('veiculos', 'modelo', 'Modelo do veículo.'),
    ('condicoes_pagamentos', 'condicao_pagamento', 'Nome.'),
    ('notas_entrada', 'numero', 'Número da nota.'),
    ('notas_saida', 'numero', 'Número da nota (gerado ao gravar).'),
    ('notas_entrada', 'modelo', 'Modelo da nota (ex.: 55).'),
    ('notas_saida', 'modelo', 'Modelo da nota (55 produto, SE serviço).'),
    ('situacoes_os', 'situacao_os', 'Nome da situação. Contendo fechad/entreg/finaliz/conclu fecha a OS; cancel cancela.'),
    ('ordem_servicos', 'numero_os', 'Número da OS (sequencial).'),
    ('ordem_servicos', 'tipo_os', 'Tipo de atendimento (ex.: NA LOJA).'),
    ('ordem_servicos', 'voltagem', 'Voltagem do aparelho (N, 110V, 220V, BIV).'),
    ('ordem_servicos', 'valor', 'Valor total dos serviços da OS.'),
    ('ordem_servicos', 'id_funcionario', 'Atendente que abriu a OS.'),
    ('produtos_os', 'aprovado', 'Aprovação da peça pelo cliente. Só APROVADO entra na nota de saída.'),
    ('notas_entrada', 'situacao', 'PENDENTE, CONFERIDA (confirmada) ou CANCELADA.'),
    ('notas_entrada', 'numero_compra', 'Pedido de compra de origem, quando a nota veio de um pedido.'),
    ('notas_entrada', 'motivo_cancelamento', 'Motivo informado ao cancelar.'),
    ('notas_saida', 'situacao', 'PENDENTE, CONFERIDA (confirmada) ou CANCELADA.'),
    ('notas_saida', 'tipo_nota', 'PRODUTO (nota de saída) ou SERVICO (nota de serviço).'),
    ('notas_saida', 'numero_os', 'OS de origem, quando a nota foi gerada a partir de uma OS.'),
    ('notas_saida', 'motivo_cancelamento', 'Motivo informado ao cancelar.'),
    ('produtos_nf_entrada', 'rateio_frete', 'Parte do frete da nota atribuída ao item (proporcional ao valor).'),
    ('produtos_nf_entrada', 'rateio_seguro', 'Parte do seguro atribuída ao item.'),
    ('produtos_nf_entrada', 'rateio_outras', 'Parte das outras despesas atribuída ao item.'),
    ('produtos_nf_entrada', 'custo_final', 'Custo unitário com rateios e desconto; é o que entra no custo médio.'),
    ('contas_pagar', 'situacao', 'PENDENTE, PAGA ou CANCELADA.'),
    ('contas_pagar_avulsa', 'situacao', 'PENDENTE, PAGA ou CANCELADA (VENCIDA é exibida pela tela quando passa do vencimento).'),
    ('contas_receber', 'situacao', 'PENDENTE, RECEBIDO ou CANCELADA.'),
    ('usuarios', 'usuario', 'Login (minúsculas, único).'),
    ('usuarios', 'email', 'E-mail (minúsculas, único).'),
    ('usuarios', 'senha', 'Hash BCrypt da senha (nunca a senha em texto).'),
    ('usuarios', 'id_funcionario', 'Funcionário vinculado ao usuário (opcional).'),
    ('modulos', 'modulo', 'Nome do módulo (ex.: CLIENTES), igual ao de Seguranca/ModulosSistema.cs.'),
    ('permissoes_usuarios', 'pode_pesquisar', 'Pode abrir a tela e consultar.'),
    ('permissoes_usuarios', 'pode_incluir', 'Pode incluir registros.'),
    ('permissoes_usuarios', 'pode_editar', 'Pode alterar (inclui confirmar notas e pagar/receber contas).'),
    ('permissoes_usuarios', 'pode_deletar', 'Pode excluir registros.'),
    ('permissoes_usuarios', 'pode_cancelar', 'Pode cancelar notas e contas avulsas.'),
    ('historico_permissoes', 'acao', 'CADASTRO, ALTERACAO ou SENHA.'),
    ('historico_permissoes', 'alteracoes', 'Resumo do que mudou (uma linha por alteração).'),
    ('historico_permissoes', 'permissoes_antes', 'Permissões antes da alteração (JSON).'),
    ('historico_permissoes', 'permissoes_depois', 'Permissões depois da alteração (JSON).'),
    ('movimentos_estoque_entrada', 'saldo_anterior', 'Saldo do produto antes do movimento.'),
    ('movimentos_estoque_entrada', 'saldo_posterior', 'Saldo do produto depois do movimento.'),
    ('movimentos_estoque_entrada', 'custo_medio_anterior', 'Custo médio antes do movimento (usado para desfazer).'),
    ('movimentos_estoque_entrada', 'custo_medio_posterior', 'Custo médio depois do movimento.'),
    ('movimentos_estoque_saida', 'saldo_anterior', 'Saldo do produto antes do movimento.'),
    ('movimentos_estoque_saida', 'saldo_posterior', 'Saldo do produto depois do movimento.'),
    ('movimento_estoque', 'tipo', 'ENTRADA ou SAIDA.')
),
descricao_generica (coluna, descricao) AS (
    -- Colunas que têm o mesmo significado em qualquer tabela.
    VALUES
    ('tipo_pessoa', 'PF (pessoa física) ou PJ (pessoa jurídica).'),
    ('cpf_cnpj', 'CPF ou CNPJ, só dígitos.'),
    ('rg_inscest', 'RG ou inscrição estadual.'),
    ('apelido', 'Apelido ou nome curto.'),
    ('nome_fantasia', 'Nome fantasia.'),
    ('logradouro', 'Endereço: rua/avenida.'),
    ('complemento', 'Endereço: complemento.'),
    ('bairro', 'Endereço: bairro.'),
    ('cep', 'CEP, só dígitos.'),
    ('fone', 'Telefone, só dígitos.'),
    ('email', 'E-mail.'),
    ('site', 'Site.'),
    ('data_nascimento', 'Data de nascimento.'),
    ('sexo', 'Sexo (M/F).'),
    ('limite_credito', 'Limite de crédito do cliente.'),
    ('data_emissao', 'Data de emissão.'),
    ('data_chegada', 'Data de chegada da mercadoria.'),
    ('data_saida', 'Data de saída da mercadoria.'),
    ('data_vencimento', 'Data de vencimento.'),
    ('data_pagamento', 'Data em que foi paga.'),
    ('data_recebimento', 'Data em que foi recebida.'),
    ('tipo_frete', 'Modalidade do frete (CIF/FOB).'),
    ('placa_veiculo', 'Placa do veículo.'),
    ('valor_produtos', 'Soma dos itens.'),
    ('valor_frete', 'Valor do frete.'),
    ('valor_seguro', 'Valor do seguro.'),
    ('outras_despesas', 'Outras despesas acessórias.'),
    ('valor_original', 'Valor da parcela.'),
    ('valor_pago', 'Valor já pago.'),
    ('valor_recebido', 'Valor já recebido.'),
    ('valor_desconto', 'Desconto em reais.'),
    ('valor_juros', 'Juros em reais.'),
    ('valor_multa', 'Multa em reais.'),
    ('percentual_desconto', 'Desconto (%).'),
    ('percentual_juros', 'Juros (%).'),
    ('percentual_multa', 'Multa (%).'),
    ('desconto_percentual', 'Desconto do item (%).'),
    ('desconto_valor', 'Desconto do item em reais.'),
    ('valor_total', 'Valor total.'),
    ('valor_unitario', 'Valor unitário.'),
    ('vlr_unit', 'Valor unitário.'),
    ('quantidade', 'Quantidade.'),
    ('custo_unitario', 'Custo unitário do movimento.'),
    ('numero_parcela', 'Número da parcela.'),
    ('total_parcelas', 'Total de parcelas.'),
    ('nota_numero', 'Número da nota de origem.'),
    ('nota_serie', 'Série da nota de origem.'),
    ('nota_modelo', 'Modelo da nota de origem.'),
    ('serie', 'Série.'),
    ('observacoes', 'Observações.'),
    ('observacao', 'Observação.'),
    ('salario', 'Salário.'),
    ('salario_base', 'Salário base da função.'),
    ('data_admissao', 'Data de admissão.'),
    ('data_demissao', 'Data de demissão.'),
    ('tipo_cnh', 'Categoria da CNH.'),
    ('numero_cnh', 'Número da CNH.'),
    ('validade_cnh', 'Validade da CNH.'),
    ('ddd', 'DDD.'),
    ('ddi', 'DDI.'),
    ('sigla', 'Sigla.'),
    ('moeda', 'Moeda.'),
    ('uf', 'Sigla do estado.'),
    ('id_parceiro', 'Fornecedor (entrada) ou cliente (saída) do movimento.'),
    ('data_movimento', 'Data e hora do movimento.'),
    ('rateio_frete', 'Parte do frete atribuída ao item (proporcional ao valor).'),
    ('rateio_seguro', 'Parte do seguro atribuída ao item.'),
    ('rateio_outras', 'Parte das outras despesas atribuída ao item.'),
    ('custo_final', 'Custo unitário com rateios e desconto.'),
    ('saldo_anterior', 'Saldo do produto antes do movimento.'),
    ('saldo_posterior', 'Saldo do produto depois do movimento.'),
    ('custo_medio_anterior', 'Custo médio antes do movimento (usado para desfazer).'),
    ('custo_medio_posterior', 'Custo médio depois do movimento.'),
    ('posicao', 'Posição/andamento do item na bancada.'),
    ('checagem', 'Item conferido pelo técnico.'),
    ('hora_fim', 'Data e hora de conclusão do item.'),
    ('tecnico', 'Técnico responsável.'),
    ('data_atendimento', 'Data do atendimento (abertura).'),
    ('data_inicio_servico', 'Data de início do serviço na bancada.'),
    ('data_hora_fim', 'Data e hora de conclusão da OS.'),
    ('solicitante', 'Quem trouxe o aparelho.'),
    ('acessorio', 'Acessórios deixados com o aparelho.'),
    ('anotacoes', 'Relato do cliente na abertura.'),
    ('obs', 'Observações técnicas.'),
    ('entregue_para', 'Quem retirou o aparelho.'),
    ('modelo_aparelho', 'Modelo do aparelho (texto livre).'),
    ('tem_garantia', 'Atendimento em garantia.'),
    ('nota_original', 'Nota de compra original (garantia).'),
    ('sistema_operacional', 'Sistema operacional instalado.'),
    ('versao_office', 'Versão do Office.'),
    ('office_ativo', 'Office ativado.'),
    ('bios', 'Versão da BIOS.'),
    ('tem_lacres', 'Aparelho com lacres intactos.'),
    ('equipamento_liga', 'Aparelho liga na entrada.'),
    ('data_compra', 'Data do pedido.'),
    ('data_previsao_entrega', 'Previsão de entrega.'),
    ('placa_mercosul', 'Placa no padrão Mercosul.'),
    ('antt', 'Registro na ANTT.'),
    ('chave_acesso', 'Chave de acesso da NF-e (44 dígitos).'),
    ('protocolo_acesso', 'Protocolo de autorização.'),
    ('data_hora_protocolo', 'Data e hora da autorização.'),
    ('data_hora_entrada', 'Data e hora da entrada.'),
    ('nat_operacao', 'Natureza da operação.'),
    ('pagina', 'Página do DANFE.'),
    ('cfop', 'CFOP do item.'),
    ('csosn', 'CSOSN do item.'),
    ('base_calc_icms', 'Base de cálculo do ICMS.'),
    ('base_calc_icms_sub', 'Base de cálculo do ICMS-ST.'),
    ('valor_icms', 'Valor do ICMS.'),
    ('valor_icms_sub', 'Valor do ICMS-ST.'),
    ('valor_ipi', 'Valor do IPI.'),
    ('aliq_icms', 'Alíquota do ICMS (%).'),
    ('aliq_ipi', 'Alíquota do IPI (%).'),
    ('peso_bruto', 'Peso bruto.'),
    ('peso_liquido', 'Peso líquido.'),
    ('especie', 'Espécie dos volumes.'),
    ('frete_por_conta', 'Responsável pelo frete.'),
    ('inf_complementar', 'Informações complementares.'),
    ('desconto', 'Desconto.')
),
tabelas AS (
    SELECT c.oid, c.relname AS tabela, c.relkind::text AS tipo,
           coalesce(d.grupo, 'Outros') AS grupo, coalesce(d.ordem, 999) AS ordem,
           coalesce(d.descricao, '') AS descricao
      FROM pg_class c
      JOIN pg_namespace n ON n.oid = c.relnamespace AND n.nspname = 'public'
      LEFT JOIN descricao_tabela d ON d.tabela = c.relname
     WHERE c.relkind IN ('r', 'v')
),
pk AS (
    SELECT con.conrelid, a.attname
      FROM pg_constraint con
      JOIN pg_attribute a ON a.attrelid = con.conrelid AND a.attnum = ANY (con.conkey)
     WHERE con.contype = 'p'
),
fk AS (
    SELECT con.conrelid, a.attname, min(ref.relname) AS referencia
      FROM pg_constraint con
      JOIN pg_attribute a ON a.attrelid = con.conrelid AND a.attnum = ANY (con.conkey)
      JOIN pg_class ref ON ref.oid = con.confrelid
     WHERE con.contype = 'f'
     GROUP BY con.conrelid, a.attname
),
colunas AS (
    SELECT t.oid, a.attnum,
           '| `' || a.attname || '` | ' || format_type(a.atttypid, a.atttypmod) || ' | '
           || CASE WHEN a.attnotnull THEN 'não' ELSE 'sim' END || ' | '
           || CASE WHEN pg_get_expr(df.adbin, df.adrelid) LIKE 'nextval(%' THEN 'sequência'
                   ELSE coalesce(replace(left(pg_get_expr(df.adbin, df.adrelid), 40), '|', '\|'), '') END || ' | '
           || concat_ws(' ',
                  CASE WHEN pk.attname IS NOT NULL THEN 'PK' END,
                  CASE WHEN fk.attname IS NOT NULL THEN 'FK → `' || fk.referencia || '`' END) || ' | '
           || coalesce(dc.descricao,
                  CASE
                      WHEN fk.attname IS NOT NULL AND a.attname = 'id_usuario_ultima_alteracao' THEN 'Usuário da última alteração (auditoria).'
                      WHEN a.attname = 'id_usuario_ultima_alteracao' THEN 'Usuário da última alteração (preenchido pelo trigger de auditoria).'
                      WHEN a.attname = 'data_criacao' THEN 'Data e hora da inclusão (trigger de auditoria).'
                      WHEN a.attname = 'data_ultima_alteracao' THEN 'Data e hora da última alteração (trigger de auditoria).'
                      WHEN a.attname = 'ativo' THEN 'Registro ativo (inativos não aparecem nas pesquisas de seleção).'
                      WHEN pk.attname IS NOT NULL AND fk.attname IS NULL AND a.attname LIKE 'id\_%' THEN 'Identificador.'
                      WHEN a.attname = 'numero' AND a.atttypid = 'integer'::regtype THEN 'Endereço: número.'
                      WHEN a.attname = 'numero' THEN 'Número da nota.'
                      WHEN a.attname = 'modelo' AND t.tabela <> 'modelos' THEN 'Modelo da nota.'
                      WHEN a.attname = 'marca' AND t.tabela <> 'marcas' THEN 'Marca (texto).'
                      WHEN a.attname = 'id_produto' THEN 'Produto.'
                      WHEN a.attname = 'id_fornecedor' THEN 'Fornecedor.'
                      WHEN dg.descricao IS NOT NULL THEN dg.descricao
                      WHEN fk.attname IS NOT NULL THEN 'Referência a ' || replace(fk.referencia, '_', ' ') || '.'
                      -- Coluna com o nome da própria tabela (estados.estado, produtos.produto...): o nome do registro.
                      WHEN position(a.attname in t.tabela) = 1 AND format_type(a.atttypid, a.atttypmod) LIKE 'character%' THEN 'Nome.'
                      ELSE ''
                  END) || ' |' AS linha
      FROM tabelas t
      JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum > 0 AND NOT a.attisdropped
      LEFT JOIN pg_attrdef df ON df.adrelid = t.oid AND df.adnum = a.attnum
      LEFT JOIN pk ON pk.conrelid = t.oid AND pk.attname = a.attname
      LEFT JOIN fk ON fk.conrelid = t.oid AND fk.attname = a.attname
      LEFT JOIN descricao_coluna dc ON dc.tabela = t.tabela AND dc.coluna = a.attname
      LEFT JOIN descricao_generica dg ON dg.coluna = a.attname
),
unicos AS (
    SELECT i.indrelid AS oid,
           string_agg('`' || ic.relname || '`', ', ' ORDER BY ic.relname) AS lista
      FROM pg_index i
      JOIN pg_class ic ON ic.oid = i.indexrelid
     WHERE i.indisunique AND NOT i.indisprimary
     GROUP BY i.indrelid
),
secoes AS (
    SELECT t.grupo, t.ordem, t.tabela,
           '### `' || t.tabela || '`' || CASE WHEN t.tipo = 'v' THEN ' (view)' ELSE '' END || E'\n\n'
           || CASE WHEN t.descricao <> '' THEN t.descricao || E'\n\n' ELSE '' END
           || E'| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |\n|---|---|---|---|---|---|\n'
           || (SELECT string_agg(c.linha, E'\n' ORDER BY c.attnum) FROM colunas c WHERE c.oid = t.oid)
           || coalesce(E'\n\nÍndices únicos: ' || u.lista || '.', '') AS texto
      FROM tabelas t
      LEFT JOIN unicos u ON u.oid = t.oid
)
SELECT '# 07 — Dicionário de Dados' || E'\n\n'
    || '> Gerado por `scripts/dicionario-de-dados.sql` a partir do banco `' || current_database() || '` em '
    || to_char(now(), 'DD/MM/YYYY') || '. Não edite à mão: ajuste as descrições no script e gere de novo.' || E'\n\n'
    || 'Convenções: todas as tabelas têm as colunas de auditoria `data_criacao`, `data_ultima_alteracao` e '
    || '`id_usuario_ultima_alteracao`, preenchidas pelo trigger `trg_set_data_alteracao`. '
    || '"Nulo = sim" indica coluna opcional. PK = chave primária; FK = chave estrangeira.' || E'\n\n'
    || (SELECT string_agg(g.texto, E'\n\n' ORDER BY g.ordem)
          FROM (SELECT grupo, min(ordem) AS ordem,
                       '## ' || grupo || E'\n\n' || string_agg(texto, E'\n\n' ORDER BY ordem, tabela) AS texto
                  FROM secoes GROUP BY grupo) g)
    || E'\n';
