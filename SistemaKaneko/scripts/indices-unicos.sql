-- Índices únicos para impedir cadastros duplicados.
--
-- Hoje só usuarios e modulos têm UNIQUE: as telas tratam o erro 23505 ("já existe..."),
-- mas o banco nunca o gera, então é possível gravar o mesmo país, CPF/CNPJ etc. duas vezes.
--
-- Como rodar (precisa ser o dono das tabelas, ou seja, o usuário postgres; o adminkerp não pode criar índices):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/indices-unicos.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/indices-unicos.sql      (servidor, com o túnel do PuTTY)
--
-- Etapa 1 lista as duplicatas existentes. Se houver alguma, o script PARA sem alterar nada:
-- resolva os registros listados (corrigir o nome ou excluir o repetido) e rode de novo.
-- Etapa 2 cria todos os índices numa única transação (ou cria todos, ou nenhum).
--
-- Regras: nomes são comparados sem diferenciar maiúsculas/minúsculas e sem espaços nas pontas;
-- CPF/CNPJ e placas vazios ou nulos não entram na regra.

\set ON_ERROR_STOP on

-- ===================== Etapa 1: duplicatas existentes =====================

CREATE TEMP VIEW duplicatas AS
          SELECT 'paises' AS tabela, upper(btrim(pais)) AS valor, count(*) AS qtd, string_agg(id_pais::text, ', ') AS ids
            FROM paises GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'estados (UF por país)', id_pais || ' / ' || upper(btrim(uf)), count(*), string_agg(id_estado::text, ', ')
            FROM estados GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'estados (nome por país)', id_pais || ' / ' || upper(btrim(estado)), count(*), string_agg(id_estado::text, ', ')
            FROM estados GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'cidades (nome por estado)', id_estado || ' / ' || upper(btrim(cidade)), count(*), string_agg(id_cidade::text, ', ')
            FROM cidades GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'clientes (CPF/CNPJ)', btrim(cpf_cnpj), count(*), string_agg(id_cliente::text, ', ')
            FROM clientes WHERE btrim(cpf_cnpj) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'fornecedores (CPF/CNPJ)', btrim(cpf_cnpj), count(*), string_agg(id_fornecedor::text, ', ')
            FROM fornecedores WHERE btrim(cpf_cnpj) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'transportadores (CPF/CNPJ)', btrim(cpf_cnpj), count(*), string_agg(id_transportador::text, ', ')
            FROM transportadores WHERE btrim(cpf_cnpj) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'funcionarios (CPF/CNPJ)', btrim(cpf_cnpj), count(*), string_agg(id_funcionario::text, ', ')
            FROM funcionarios WHERE btrim(cpf_cnpj) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'veiculos (placa)', upper(btrim(placa_veiculo)), count(*), string_agg(id_veiculo::text, ', ')
            FROM veiculos WHERE btrim(placa_veiculo) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'veiculos (placa Mercosul)', upper(btrim(placa_mercosul)), count(*), string_agg(id_veiculo::text, ', ')
            FROM veiculos WHERE btrim(placa_mercosul) <> '' GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'produtos (nome por marca)', coalesce(id_marca, 0) || ' / ' || upper(btrim(produto)), count(*), string_agg(id_produto::text, ', ')
            FROM produtos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'modelos (nome por marca)', coalesce(id_marca, 0) || ' / ' || upper(btrim(modelo)), count(*), string_agg(id_modelo::text, ', ')
            FROM modelos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'defeitos (nome por tipo)', coalesce(id_tipo_defeito, 0) || ' / ' || upper(btrim(defeito)), count(*), string_agg(id_defeito::text, ', ')
            FROM defeitos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'marcas', upper(btrim(marca)), count(*), string_agg(id_marca::text, ', ')
            FROM marcas GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'categorias_produtos', upper(btrim(categoria_produto)), count(*), string_agg(id_categoria_produto::text, ', ')
            FROM categorias_produtos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'categorias_servicos', upper(btrim(categoria_servico)), count(*), string_agg(id_categoria_servico::text, ', ')
            FROM categorias_servicos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'servicos', upper(btrim(servico)), count(*), string_agg(id_servico::text, ', ')
            FROM servicos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'procedimentos', upper(btrim(procedimento)), count(*), string_agg(id_procedimento::text, ', ')
            FROM procedimentos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'tipos_defeitos', upper(btrim(tipo_defeito)), count(*), string_agg(id_tipo_defeito::text, ', ')
            FROM tipos_defeitos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'aparelhos', upper(btrim(aparelho)), count(*), string_agg(id_aparelho::text, ', ')
            FROM aparelhos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'funcoes_funcionarios', upper(btrim(funcao_funcionario)), count(*), string_agg(id_funcao_funcionario::text, ', ')
            FROM funcoes_funcionarios GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'formas_pagamentos', upper(btrim(forma_pagamento)), count(*), string_agg(id_forma_pagamento::text, ', ')
            FROM formas_pagamentos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'condicoes_pagamentos', upper(btrim(condicao_pagamento)), count(*), string_agg(id_condicao_pagamento::text, ', ')
            FROM condicoes_pagamentos GROUP BY 1, 2 HAVING count(*) > 1
UNION ALL SELECT 'situacoes_os', upper(btrim(situacao_os)), count(*), string_agg(id_situacao_os::text, ', ')
            FROM situacoes_os GROUP BY 1, 2 HAVING count(*) > 1;

SELECT count(*) > 0 AS tem_duplicatas FROM duplicatas \gset

\if :tem_duplicatas
    \echo
    \echo 'Existem cadastros duplicados. Nenhum índice foi criado.'
    \echo 'Corrija ou exclua os registros abaixo (coluna ids) e rode o script de novo:'
    SELECT tabela, valor, qtd, ids FROM duplicatas ORDER BY tabela, valor;
    \quit
\endif

\echo 'Nenhuma duplicata encontrada. Criando os índices...'

-- ===================== Etapa 2: índices únicos =====================

BEGIN;

CREATE UNIQUE INDEX IF NOT EXISTS ux_paises_pais              ON paises (upper(btrim(pais)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_estados_pais_uf          ON estados (id_pais, upper(btrim(uf)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_estados_pais_estado      ON estados (id_pais, upper(btrim(estado)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_cidades_estado_cidade    ON cidades (id_estado, upper(btrim(cidade)));

CREATE UNIQUE INDEX IF NOT EXISTS ux_clientes_cpf_cnpj        ON clientes (btrim(cpf_cnpj))        WHERE btrim(cpf_cnpj) <> '';
CREATE UNIQUE INDEX IF NOT EXISTS ux_fornecedores_cpf_cnpj    ON fornecedores (btrim(cpf_cnpj))    WHERE btrim(cpf_cnpj) <> '';
CREATE UNIQUE INDEX IF NOT EXISTS ux_transportadores_cpf_cnpj ON transportadores (btrim(cpf_cnpj)) WHERE btrim(cpf_cnpj) <> '';
CREATE UNIQUE INDEX IF NOT EXISTS ux_funcionarios_cpf_cnpj    ON funcionarios (btrim(cpf_cnpj))    WHERE btrim(cpf_cnpj) <> '';

CREATE UNIQUE INDEX IF NOT EXISTS ux_veiculos_placa           ON veiculos (upper(btrim(placa_veiculo)))  WHERE btrim(placa_veiculo) <> '';
CREATE UNIQUE INDEX IF NOT EXISTS ux_veiculos_placa_mercosul  ON veiculos (upper(btrim(placa_mercosul))) WHERE btrim(placa_mercosul) <> '';

CREATE UNIQUE INDEX IF NOT EXISTS ux_produtos_marca_produto   ON produtos (coalesce(id_marca, 0), upper(btrim(produto)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_modelos_marca_modelo     ON modelos (coalesce(id_marca, 0), upper(btrim(modelo)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_defeitos_tipo_defeito    ON defeitos (coalesce(id_tipo_defeito, 0), upper(btrim(defeito)));

CREATE UNIQUE INDEX IF NOT EXISTS ux_marcas_marca                    ON marcas (upper(btrim(marca)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_categorias_produtos_nome        ON categorias_produtos (upper(btrim(categoria_produto)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_categorias_servicos_nome        ON categorias_servicos (upper(btrim(categoria_servico)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_servicos_servico                ON servicos (upper(btrim(servico)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_procedimentos_procedimento      ON procedimentos (upper(btrim(procedimento)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_tipos_defeitos_tipo             ON tipos_defeitos (upper(btrim(tipo_defeito)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_aparelhos_aparelho              ON aparelhos (upper(btrim(aparelho)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_funcoes_funcionarios_funcao     ON funcoes_funcionarios (upper(btrim(funcao_funcionario)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_formas_pagamentos_forma         ON formas_pagamentos (upper(btrim(forma_pagamento)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_condicoes_pagamentos_condicao   ON condicoes_pagamentos (upper(btrim(condicao_pagamento)));
CREATE UNIQUE INDEX IF NOT EXISTS ux_situacoes_os_situacao           ON situacoes_os (upper(btrim(situacao_os)));

COMMIT;

\echo 'Índices únicos criados.'
