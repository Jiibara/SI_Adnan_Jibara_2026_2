-- NOT NULL nas chaves estrangeiras que as telas já exigem.
--
-- O banco aceita vazio nessas colunas, mas a tela não deixa salvar sem elas (validação do formulário
-- ou checagem ao salvar). Com o NOT NULL, um registro sem esses dados também é recusado fora das telas
-- (scripts, código novo, outro sistema).
--
-- Como rodar (precisa ser o dono das tabelas, ou seja, o usuário postgres; o adminkerp não pode alterá-las):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/obrigatorios-not-null.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/obrigatorios-not-null.sql      (servidor, com o túnel do PuTTY)
--
-- Etapa 1 lista os registros que hoje estão com alguma dessas colunas vazia. Se houver algum, o script
-- PARA sem alterar nada: preencha os registros listados (pela tela, editando o cadastro) e rode de novo.
-- Etapa 2 aplica todos os NOT NULL numa única transação (ou aplica todos, ou nenhum).
-- Pode ser rodado de novo sem problema (SET NOT NULL numa coluna que já é NOT NULL não faz nada).
--
-- Ficou de fora de propósito: servicos_os.id_funcionario (a OS técnica grava nulo quando o item não tem
-- técnico). Opcionais de verdade, que continuam aceitando vazio: condição de pagamento de clientes,
-- fornecedores, compras e notas; transportador das notas; veículo do transportador; funcionário do usuário.

\set ON_ERROR_STOP on

-- ===================== Etapa 1: registros com coluna vazia =====================

CREATE TEMP VIEW vazios AS
          SELECT 'cidades' AS tabela, 'id_estado' AS coluna, string_agg(id_cidade::text, ', ' ORDER BY id_cidade) AS registros
            FROM cidades WHERE id_estado IS NULL HAVING count(*) > 0
UNION ALL SELECT 'estados', 'id_pais', string_agg(id_estado::text, ', ' ORDER BY id_estado)
            FROM estados WHERE id_pais IS NULL HAVING count(*) > 0
UNION ALL SELECT 'clientes', 'id_cidade', string_agg(id_cliente::text, ', ' ORDER BY id_cliente)
            FROM clientes WHERE id_cidade IS NULL HAVING count(*) > 0
UNION ALL SELECT 'fornecedores', 'id_cidade', string_agg(id_fornecedor::text, ', ' ORDER BY id_fornecedor)
            FROM fornecedores WHERE id_cidade IS NULL HAVING count(*) > 0
UNION ALL SELECT 'transportadores', 'id_cidade', string_agg(id_transportador::text, ', ' ORDER BY id_transportador)
            FROM transportadores WHERE id_cidade IS NULL HAVING count(*) > 0
UNION ALL SELECT 'funcionarios', 'id_cidade', string_agg(id_funcionario::text, ', ' ORDER BY id_funcionario)
            FROM funcionarios WHERE id_cidade IS NULL HAVING count(*) > 0
UNION ALL SELECT 'funcionarios', 'id_funcao_funcionario', string_agg(id_funcionario::text, ', ' ORDER BY id_funcionario)
            FROM funcionarios WHERE id_funcao_funcionario IS NULL HAVING count(*) > 0
UNION ALL SELECT 'defeitos', 'id_tipo_defeito', string_agg(id_defeito::text, ', ' ORDER BY id_defeito)
            FROM defeitos WHERE id_tipo_defeito IS NULL HAVING count(*) > 0
UNION ALL SELECT 'produtos', 'id_marca', string_agg(id_produto::text, ', ' ORDER BY id_produto)
            FROM produtos WHERE id_marca IS NULL HAVING count(*) > 0
UNION ALL SELECT 'produtos', 'id_categoria_produto', string_agg(id_produto::text, ', ' ORDER BY id_produto)
            FROM produtos WHERE id_categoria_produto IS NULL HAVING count(*) > 0
UNION ALL SELECT 'servicos', 'id_categoria_servico', string_agg(id_servico::text, ', ' ORDER BY id_servico)
            FROM servicos WHERE id_categoria_servico IS NULL HAVING count(*) > 0
UNION ALL SELECT 'veiculos', 'id_marca', string_agg(id_veiculo::text, ', ' ORDER BY id_veiculo)
            FROM veiculos WHERE id_marca IS NULL HAVING count(*) > 0
UNION ALL SELECT 'veiculos', 'id_estado', string_agg(id_veiculo::text, ', ' ORDER BY id_veiculo)
            FROM veiculos WHERE id_estado IS NULL HAVING count(*) > 0
UNION ALL SELECT 'ordem_servicos (nº OS)', 'id_cliente', string_agg(numero_os::text, ', ' ORDER BY numero_os)
            FROM ordem_servicos WHERE id_cliente IS NULL HAVING count(*) > 0
UNION ALL SELECT 'ordem_servicos (nº OS)', 'id_aparelho', string_agg(numero_os::text, ', ' ORDER BY numero_os)
            FROM ordem_servicos WHERE id_aparelho IS NULL HAVING count(*) > 0
UNION ALL SELECT 'ordem_servicos (nº OS)', 'id_funcionario', string_agg(numero_os::text, ', ' ORDER BY numero_os)
            FROM ordem_servicos WHERE id_funcionario IS NULL HAVING count(*) > 0
UNION ALL SELECT 'ordem_servicos (nº OS)', 'id_situacao_os', string_agg(numero_os::text, ', ' ORDER BY numero_os)
            FROM ordem_servicos WHERE id_situacao_os IS NULL HAVING count(*) > 0
UNION ALL SELECT 'contas_pagar_avulsa (nota/série/modelo/fornecedor/parcela)', 'id_condicao_pagamento',
                 string_agg(concat_ws('/', nota_numero, nota_serie, nota_modelo, id_fornecedor, numero_parcela), ', ')
            FROM contas_pagar_avulsa WHERE id_condicao_pagamento IS NULL HAVING count(*) > 0
UNION ALL SELECT 'contas_pagar_avulsa (nota/série/modelo/fornecedor/parcela)', 'id_forma_pagamento',
                 string_agg(concat_ws('/', nota_numero, nota_serie, nota_modelo, id_fornecedor, numero_parcela), ', ')
            FROM contas_pagar_avulsa WHERE id_forma_pagamento IS NULL HAVING count(*) > 0
UNION ALL SELECT 'parcelas (condição/parcela)', 'id_forma_pagamento',
                 string_agg(id_condicao_pagamento || '/' || numero_parcela, ', ' ORDER BY id_condicao_pagamento, numero_parcela)
            FROM parcelas WHERE id_forma_pagamento IS NULL HAVING count(*) > 0;

SELECT count(*) > 0 AS tem_vazios FROM vazios \gset

\if :tem_vazios
    \echo
    \echo 'Existem registros com campos obrigatórios vazios. Nenhuma coluna foi alterada.'
    \echo 'Preencha os registros abaixo (coluna registros = códigos) e rode o script de novo:'
    SELECT tabela, coluna, registros FROM vazios ORDER BY tabela, coluna;
    \quit
\endif

-- ===================== Etapa 2: NOT NULL =====================

BEGIN;

ALTER TABLE cidades             ALTER COLUMN id_estado             SET NOT NULL;
ALTER TABLE estados             ALTER COLUMN id_pais               SET NOT NULL;
ALTER TABLE clientes            ALTER COLUMN id_cidade             SET NOT NULL;
ALTER TABLE fornecedores        ALTER COLUMN id_cidade             SET NOT NULL;
ALTER TABLE transportadores     ALTER COLUMN id_cidade             SET NOT NULL;
ALTER TABLE funcionarios        ALTER COLUMN id_cidade             SET NOT NULL,
                                ALTER COLUMN id_funcao_funcionario SET NOT NULL;
ALTER TABLE defeitos            ALTER COLUMN id_tipo_defeito       SET NOT NULL;
ALTER TABLE produtos            ALTER COLUMN id_marca              SET NOT NULL,
                                ALTER COLUMN id_categoria_produto  SET NOT NULL;
ALTER TABLE servicos            ALTER COLUMN id_categoria_servico  SET NOT NULL;
ALTER TABLE veiculos            ALTER COLUMN id_marca              SET NOT NULL,
                                ALTER COLUMN id_estado             SET NOT NULL;
ALTER TABLE ordem_servicos      ALTER COLUMN id_cliente            SET NOT NULL,
                                ALTER COLUMN id_aparelho           SET NOT NULL,
                                ALTER COLUMN id_funcionario        SET NOT NULL,
                                ALTER COLUMN id_situacao_os        SET NOT NULL;
ALTER TABLE contas_pagar_avulsa ALTER COLUMN id_condicao_pagamento SET NOT NULL,
                                ALTER COLUMN id_forma_pagamento    SET NOT NULL;
ALTER TABLE parcelas            ALTER COLUMN id_forma_pagamento    SET NOT NULL;

COMMIT;

\echo
\echo 'NOT NULL aplicado em todas as colunas obrigatórias.'
