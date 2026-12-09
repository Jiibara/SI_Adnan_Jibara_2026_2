# 07 — Dicionário de Dados

> Gerado por `scripts/dicionario-de-dados.sql` a partir do banco `kerp_teste` em 09/12/2026. Não edite à mão: ajuste as descrições no script e gere de novo.

Convenções: todas as tabelas têm as colunas de auditoria `data_criacao`, `data_ultima_alteracao` e `id_usuario_ultima_alteracao`, preenchidas pelo trigger `trg_set_data_alteracao`. "Nulo = sim" indica coluna opcional. PK = chave primária; FK = chave estrangeira.

## Localização

### `paises`

Países.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_pais` | integer | não | sequência | PK | Identificador. |
| `pais` | character varying(55) | não |  |  | Nome. |
| `sigla` | character(3) | sim |  |  | Sigla. |
| `ddi` | character varying(5) | sim |  |  | DDI. |
| `moeda` | character varying(5) | sim |  |  | Moeda. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_paises_pais`.

### `estados`

Estados (UF) de cada país.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_estado` | integer | não | sequência | PK | Identificador. |
| `estado` | character varying(20) | não |  |  | Nome. |
| `uf` | character(2) | sim |  |  | Sigla do estado. |
| `id_pais` | integer | não |  | FK → `paises` | Referência a paises. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_estados_pais_estado`, `ux_estados_pais_uf`.

### `cidades`

Cidades de cada estado.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_cidade` | integer | não | sequência | PK | Identificador. |
| `cidade` | character varying(40) | não |  |  | Nome. |
| `ddd` | character varying(3) | sim |  |  | DDD. |
| `id_estado` | integer | não |  | FK → `estados` | Referência a estados. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_cidades_estado_cidade`.

## Pessoas

### `clientes`

Clientes (pessoa física ou jurídica) atendidos pela assistência.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_cliente` | integer | não | sequência | PK | Identificador. |
| `tipo_pessoa` | character(2) | não | 'PJ'::bpchar |  | PF (pessoa física) ou PJ (pessoa jurídica). |
| `cliente` | character varying(50) | não |  |  | Nome. |
| `apelido` | character varying(50) | não |  |  | Apelido ou nome curto. |
| `logradouro` | character varying(50) | sim |  |  | Endereço: rua/avenida. |
| `numero` | integer | sim |  |  | Endereço: número. |
| `complemento` | character varying(25) | sim |  |  | Endereço: complemento. |
| `bairro` | character varying(25) | sim |  |  | Endereço: bairro. |
| `cep` | character varying(8) | sim |  |  | CEP, só dígitos. |
| `id_cidade` | integer | não |  | FK → `cidades` | Referência a cidades. |
| `fone` | character varying(15) | sim |  |  | Telefone, só dígitos. |
| `email` | character varying(50) | sim |  |  | E-mail. |
| `rg_inscest` | character varying(13) | sim |  |  | RG ou inscrição estadual. |
| `cpf_cnpj` | character varying(14) | sim |  |  | CPF ou CNPJ, só dígitos. |
| `data_nascimento` | date | sim |  |  | Data de nascimento. |
| `sexo` | character(1) | sim |  |  | Sexo (M/F). |
| `id_condicao_pagamento` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `limite_credito` | integer | sim |  |  | Limite de crédito do cliente. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_clientes_cpf_cnpj`.

### `fornecedores`

Fornecedores de produtos e serviços.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_fornecedor` | integer | não | sequência | PK | Identificador. |
| `tipo_pessoa` | character(2) | não | 'PJ'::bpchar |  | PF (pessoa física) ou PJ (pessoa jurídica). |
| `fornecedor` | character varying(50) | sim |  |  | Nome. |
| `nome_fantasia` | character varying(50) | sim |  |  | Nome fantasia. |
| `logradouro` | character varying(50) | sim |  |  | Endereço: rua/avenida. |
| `numero` | integer | sim |  |  | Endereço: número. |
| `complemento` | character varying(25) | sim |  |  | Endereço: complemento. |
| `bairro` | character varying(25) | sim |  |  | Endereço: bairro. |
| `cep` | character varying(8) | sim |  |  | CEP, só dígitos. |
| `id_cidade` | integer | não |  | FK → `cidades` | Referência a cidades. |
| `fone` | character varying(15) | sim |  |  | Telefone, só dígitos. |
| `email` | character varying(50) | sim |  |  | E-mail. |
| `site` | character varying(50) | sim |  |  | Site. |
| `rg_inscest` | character varying(14) | sim |  |  | RG ou inscrição estadual. |
| `cpf_cnpj` | character varying(14) | sim |  |  | CPF ou CNPJ, só dígitos. |
| `id_condicao` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_fornecedores_cpf_cnpj`.

### `transportadores`

Transportadoras usadas nas notas fiscais.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_transportador` | integer | não | sequência | PK | Identificador. |
| `tipo_pessoa` | character(2) | não | 'PJ'::bpchar |  | PF (pessoa física) ou PJ (pessoa jurídica). |
| `transportador` | character varying(50) | sim |  |  | Nome. |
| `nome_fantasia` | character varying(50) | sim |  |  | Nome fantasia. |
| `logradouro` | character varying(50) | sim |  |  | Endereço: rua/avenida. |
| `numero` | integer | sim |  |  | Endereço: número. |
| `complemento` | character varying(25) | sim |  |  | Endereço: complemento. |
| `bairro` | character varying(25) | sim |  |  | Endereço: bairro. |
| `cep` | character varying(8) | sim |  |  | CEP, só dígitos. |
| `id_cidade` | integer | não |  | FK → `cidades` | Referência a cidades. |
| `fone` | character varying(15) | sim |  |  | Telefone, só dígitos. |
| `email` | character varying(50) | sim |  |  | E-mail. |
| `site` | character varying(50) | sim |  |  | Site. |
| `rg_inscest` | character varying(14) | sim |  |  | RG ou inscrição estadual. |
| `cpf_cnpj` | character varying(14) | sim |  |  | CPF ou CNPJ, só dígitos. |
| `id_condicao` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `id_veiculo` | integer | sim |  | FK → `veiculos` | Referência a veiculos. |

Índices únicos: `ux_transportadores_cpf_cnpj`.

### `veiculos`

Veículos das transportadoras.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_veiculo` | integer | não | sequência | PK | Identificador. |
| `modelo` | character varying(20) | sim |  |  | Modelo do veículo. |
| `id_marca` | integer | não |  | FK → `marcas` | Referência a marcas. |
| `placa_veiculo` | character varying(11) | sim |  |  | Placa do veículo. |
| `placa_mercosul` | character varying(7) | sim |  |  | Placa no padrão Mercosul. |
| `id_estado` | integer | não |  | FK → `estados` | Referência a estados. |
| `antt` | character varying(8) | sim |  |  | Registro na ANTT. |
| `id_transportador` | integer | sim |  | FK → `transportadores` | Referência a transportadores. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_veiculos_placa`, `ux_veiculos_placa_mercosul`.

### `funcoes_funcionarios`

Funções (cargos) dos funcionários.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_funcao_funcionario` | integer | não | sequência | PK | Identificador. |
| `funcao_funcionario` | character varying(20) | não |  |  | Nome. |
| `salario_base` | numeric(10,2) | não |  |  | Salário base da função. |
| `tipo_cnh` | character varying(10) | sim |  |  | Categoria da CNH. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_funcoes_funcionarios_funcao`.

### `funcionarios`

Funcionários da loja (atendentes, técnicos...).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_funcionario` | integer | não | sequência | PK | Identificador. |
| `tipo_pessoa` | character(2) | não | 'PF'::bpchar |  | PF (pessoa física) ou PJ (pessoa jurídica). |
| `funcionario` | character varying(50) | não |  |  | Nome. |
| `apelido` | character varying(50) | não |  |  | Apelido ou nome curto. |
| `logradouro` | character varying(50) | sim |  |  | Endereço: rua/avenida. |
| `numero` | integer | sim |  |  | Endereço: número. |
| `complemento` | character varying(25) | sim |  |  | Endereço: complemento. |
| `bairro` | character varying(25) | sim |  |  | Endereço: bairro. |
| `cep` | character varying(8) | sim |  |  | CEP, só dígitos. |
| `id_cidade` | integer | não |  | FK → `cidades` | Referência a cidades. |
| `fone` | character varying(15) | sim |  |  | Telefone, só dígitos. |
| `email` | character varying(30) | sim |  |  | E-mail. |
| `rg_inscest` | character varying(13) | sim |  |  | RG ou inscrição estadual. |
| `cpf_cnpj` | character varying(14) | sim |  |  | CPF ou CNPJ, só dígitos. |
| `tipo_cnh` | character varying(10) | sim |  |  | Categoria da CNH. |
| `numero_cnh` | integer | sim |  |  | Número da CNH. |
| `validade_cnh` | date | sim |  |  | Validade da CNH. |
| `data_nascimento` | date | sim |  |  | Data de nascimento. |
| `sexo` | character(1) | sim |  |  | Sexo (M/F). |
| `data_admissao` | date | não |  |  | Data de admissão. |
| `data_demissao` | date | sim |  |  | Data de demissão. |
| `salario` | numeric(10,2) | não |  |  | Salário. |
| `id_funcao_funcionario` | integer | não |  | FK → `funcoes_funcionarios` | Referência a funcoes funcionarios. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_funcionarios_cpf_cnpj`.

## Produtos e serviços

### `marcas`

Marcas de produtos e de aparelhos.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_marca` | integer | não | sequência | PK | Identificador. |
| `marca` | character varying(20) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_marcas_marca`.

### `modelos`

Modelos de aparelhos, por marca.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_modelo` | integer | não | sequência | PK | Identificador. |
| `modelo` | character varying(40) | não |  |  | Nome. |
| `id_marca` | integer | não |  | FK → `marcas` | Referência a marcas. |
| `ativo` | boolean | sim | true |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_modelos_marca_modelo`.

### `categorias_produtos`

Categorias de produtos.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_categoria_produto` | integer | não | sequência | PK | Identificador. |
| `categoria_produto` | character varying(20) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_categorias_produtos_nome`.

### `produtos`

Produtos (peças e acessórios) com saldo em estoque e custo médio.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_produto` | integer | não | sequência | PK | Identificador. |
| `produto` | character varying(20) | não |  |  | Nome. |
| `id_marca` | integer | não |  | FK → `marcas` | Referência a marcas. |
| `id_categoria_produto` | integer | não |  | FK → `categorias_produtos` | Referência a categorias produtos. |
| `preco_compra` | numeric(10,2) | sim |  |  | Preço de compra de referência. |
| `preco_venda` | numeric(10,2) | sim |  |  | Preço de venda sugerido. |
| `saldo` | numeric(12,3) | não | 0 |  | Quantidade em estoque. Só é alterada pela confirmação/cancelamento de notas. |
| `custo_medio` | numeric(12,4) | não | 0 |  | Custo médio ponderado. Recalculado a cada entrada. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `unidade` | character varying(5) | não |  |  | Unidade de medida (UN, CX...). |

Índices únicos: `ux_produtos_marca_produto`.

### `categorias_servicos`

Categorias de serviços.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_categoria_servico` | integer | não | sequência | PK | Identificador. |
| `categoria_servico` | character varying(10) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_categorias_servicos_nome`.

### `servicos`

Serviços prestados, com valor padrão.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_servico` | integer | não | sequência | PK | Identificador. |
| `servico` | character varying(20) | não |  |  | Nome. |
| `id_categoria_servico` | integer | não |  | FK → `categorias_servicos` | Referência a categorias servicos. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `valor` | numeric(10,2) | sim |  |  | Valor padrão do serviço. |

Índices únicos: `ux_servicos_servico`.

### `procedimentos`

Procedimentos técnicos executados na OS.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_procedimento` | integer | não | sequência | PK | Identificador. |
| `procedimento` | character varying(40) | não |  |  | Nome. |
| `ativo` | boolean | sim | true |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_procedimentos_procedimento`.

## Pagamento

### `formas_pagamentos`

Formas de pagamento (dinheiro, PIX, boleto...).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_forma_pagamento` | integer | não | sequência | PK | Identificador. |
| `forma_pagamento` | character varying(20) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_formas_pagamentos_forma`.

### `condicoes_pagamentos`

Condições de pagamento (à vista, 30/60/90...), com juros, multa e desconto.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_condicao_pagamento` | integer | não | sequência | PK | Identificador. |
| `condicao_pagamento` | character varying(35) | não |  |  | Nome. |
| `numero_parcela` | integer | sim |  |  | Quantidade de parcelas. |
| `percentual_juro` | numeric(10,2) | sim | 0.00 |  | Juros ao mês (%) em caso de atraso, proporcionais aos dias (calculados automaticamente ao pagar ou receber a parcela). |
| `percentual_multa` | numeric(10,2) | sim | 0.00 |  | Multa (%) em caso de atraso. |
| `percentual_desconto` | numeric(10,2) | sim | 0.00 |  | Desconto (%) para pagamento até o vencimento. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_condicoes_pagamentos_condicao`.

### `parcelas`

Parcelas de cada condição de pagamento: percentual, dias e forma.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_condicao_pagamento` | integer | não |  | PK FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `numero_parcela` | integer | não |  | PK | Número da parcela. |
| `percentual` | numeric(5,2) | não |  |  | Percentual do total da nota nesta parcela (a soma das parcelas é 100%). |
| `dias` | integer | não | 0 |  | Dias após a emissão da nota para o vencimento. |
| `id_forma_pagamento` | integer | não |  | FK → `formas_pagamentos` | Referência a formas pagamentos. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

## Ordem de serviço

### `aparelhos`

Tipos de aparelho recebidos (notebook, desktop, monitor...).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_aparelho` | integer | não | sequência | PK | Identificador. |
| `aparelho` | character varying(15) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_aparelhos_aparelho`.

### `tipos_defeitos`

Tipos de defeito (hardware, software, energia...).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_tipo_defeito` | integer | não | sequência | PK | Identificador. |
| `tipo_defeito` | character varying(30) | não |  |  | Nome. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_tipos_defeitos_tipo`.

### `defeitos`

Defeitos relatados pelo cliente, por tipo.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_defeito` | integer | não | sequência | PK | Identificador. |
| `defeito` | character varying(50) | não |  |  | Nome. |
| `id_tipo_defeito` | integer | não |  | FK → `tipos_defeitos` | Referência a tipos defeitos. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_defeitos_tipo_defeito`.

### `situacoes_os`

Situações da OS. O nome define se a OS está aberta, fechada ou cancelada.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_situacao_os` | integer | não | sequência | PK | Identificador. |
| `situacao_os` | character varying(20) | não |  |  | Nome da situação. Contendo fechad/entreg/finaliz/conclu fecha a OS; cancel cancela. |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_situacoes_os_situacao`.

### `ordem_servicos`

Ordem de serviço: abertura (atendimento) e parte técnica.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não | sequência | PK | Número da OS (sequencial). |
| `data_atendimento` | date | sim |  |  | Data do atendimento (abertura). |
| `data_inicio_servico` | date | sim |  |  | Data de início do serviço na bancada. |
| `solicitante` | character varying(20) | sim |  |  | Quem trouxe o aparelho. |
| `acessorio` | character varying(50) | sim |  |  | Acessórios deixados com o aparelho. |
| `anotacoes` | character varying(150) | sim |  |  | Relato do cliente na abertura. |
| `observacoes` | character varying(150) | sim |  |  | Observações. |
| `entregue_para` | character varying(20) | sim |  |  | Quem retirou o aparelho. |
| `data_hora_fim` | timestamp without time zone | sim |  |  | Data e hora de conclusão da OS. |
| `posicao` | character varying(5) | sim |  |  | Posição/andamento do item na bancada. |
| `checagem` | boolean | não | false |  | Item conferido pelo técnico. |
| `obs` | character varying(150) | sim |  |  | Observações técnicas. |
| `serie` | character varying(10) | sim |  |  | Série. |
| `modelo_aparelho` | character varying(30) | sim |  |  | Modelo do aparelho (texto livre). |
| `tem_garantia` | boolean | não | false |  | Atendimento em garantia. |
| `voltagem` | character varying(5) | sim |  |  | Voltagem do aparelho (N, 110V, 220V, BIV). |
| `sistema_operacional` | character varying(10) | sim |  |  | Sistema operacional instalado. |
| `versao_office` | character varying(10) | sim |  |  | Versão do Office. |
| `office_ativo` | boolean | não | false |  | Office ativado. |
| `bios` | character varying(15) | sim |  |  | Versão da BIOS. |
| `tem_lacres` | boolean | não | false |  | Aparelho com lacres intactos. |
| `equipamento_liga` | boolean | não | false |  | Aparelho liga na entrada. |
| `senha` | character varying(30) | sim |  |  | Senha do equipamento informada pelo cliente. |
| `id_cliente` | integer | não |  | FK → `clientes` | Referência a clientes. |
| `id_aparelho` | integer | não |  | FK → `aparelhos` | Referência a aparelhos. |
| `id_situacao_os` | integer | não |  | FK → `situacoes_os` | Referência a situacoes os. |
| `data_ultima_alteracao` | timestamp without time zone | sim |  |  | Data e hora da última alteração (trigger de auditoria). |
| `tipo_os` | character varying(10) | sim |  |  | Tipo de atendimento (ex.: NA LOJA). |
| `ativo` | boolean | sim |  |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `id_funcionario` | integer | não |  | FK → `funcionarios` | Atendente que abriu a OS. |
| `nota_original` | character varying(20) | sim |  |  | Nota de compra original (garantia). |
| `valor` | numeric(10,2) | não | 0 |  | Valor total dos serviços da OS. |

### `defeitos_os`

Defeitos relatados em cada OS.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não |  | PK FK → `ordem_servicos` | Referência a ordem servicos. |
| `id_defeito` | integer | não |  | PK FK → `defeitos` | Referência a defeitos. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `servicos_os`

Serviços executados em cada OS.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não |  | PK FK → `ordem_servicos` | Referência a ordem servicos. |
| `id_servico` | integer | não |  | PK FK → `servicos` | Referência a servicos. |
| `quantidade` | integer | sim |  |  | Quantidade. |
| `vlr_unit` | numeric(10,2) | sim |  |  | Valor unitário. |
| `tecnico` | character varying(30) | sim |  |  | Técnico responsável. |
| `hora_fim` | timestamp without time zone | sim |  |  | Data e hora de conclusão do item. |
| `checagem` | boolean | não | false |  | Item conferido pelo técnico. |
| `posicao` | character varying(5) | sim |  |  | Posição/andamento do item na bancada. |
| `observacao` | character varying(150) | sim |  |  | Observação. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `desconto_percentual` | numeric(5,2) | não | 0 |  | Desconto do item (%). |
| `desconto_valor` | numeric(10,2) | não | 0 |  | Desconto do item em reais. |
| `id_funcionario` | integer | sim |  | FK → `funcionarios` | Referência a funcionarios. |

### `produtos_os`

Peças usadas em cada OS (com aprovação do cliente).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não |  | PK FK → `ordem_servicos` | Referência a ordem servicos. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | integer | sim |  |  | Quantidade. |
| `vlr_unit` | numeric(10,2) | sim |  |  | Valor unitário. |
| `aprovado` | character varying(10) | sim |  |  | Aprovação da peça pelo cliente. Só APROVADO entra na nota de saída. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `desconto_percentual` | numeric(5,2) | não | 0 |  | Desconto do item (%). |
| `desconto_valor` | numeric(10,2) | não | 0 |  | Desconto do item em reais. |

### `procedimentos_os`

Procedimentos executados em cada OS.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não |  | PK FK → `ordem_servicos` | Referência a ordem servicos. |
| `id_procedimento` | integer | não |  | PK FK → `procedimentos` | Referência a procedimentos. |
| `hora_fim` | timestamp without time zone | sim |  |  | Data e hora de conclusão do item. |
| `posicao` | character varying(5) | sim |  |  | Posição/andamento do item na bancada. |
| `checagem` | boolean | não | false |  | Item conferido pelo técnico. |
| `observacao` | character varying(150) | sim |  |  | Observação. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `equipamentos_os`

Componentes do equipamento registrados na OS (processador, memória...).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_os` | integer | não |  | PK FK → `ordem_servicos` | Referência a ordem servicos. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | integer | sim |  |  | Quantidade. |
| `observacao` | character varying(150) | sim |  |  | Observação. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

## Compras e fiscal

### `compras`

Pedidos de compra a fornecedores.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_compra` | integer | não | sequência | PK | Número do pedido de compra. |
| `id_fornecedor` | integer | não |  | FK → `fornecedores` | Fornecedor. |
| `data_compra` | date | não | CURRENT_DATE |  | Data do pedido. |
| `data_previsao_entrega` | date | sim |  |  | Previsão de entrega. |
| `id_condicao_pagamento` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `valor_produtos` | numeric(10,2) | não | 0.00 |  | Soma dos itens. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_frete` | numeric(10,2) | não | 0.00 |  | Valor do frete. |
| `valor_seguro` | numeric(10,2) | não | 0.00 |  | Valor do seguro. |
| `outras_despesas` | numeric(10,2) | não | 0.00 |  | Outras despesas acessórias. |
| `valor_total` | numeric(10,2) | não | 0.00 |  | Valor total. |
| `observacoes` | text | sim |  |  | Observações. |
| `situacao` | character varying(20) | não | 'ABERTA'::character varying |  | ABERTA, PENDENTE, PARCIAL, RECEBIDA ou CANCELADA. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `produtos_compras`

Itens de cada pedido de compra.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero_compra` | integer | não |  | PK FK → `compras` | Referência a compras. |
| `id_fornecedor` | integer | não |  |  | Fornecedor. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | numeric(10,2) | não |  |  | Quantidade. |
| `valor_unitario` | numeric(10,2) | não |  |  | Valor unitário. |
| `desconto_percentual` | numeric(10,2) | não | 0.00 |  | Desconto do item (%). |
| `desconto_valor` | numeric(10,2) | não | 0.00 |  | Desconto do item em reais. |
| `valor_total` | numeric(10,2) | não | 0.00 |  | Valor total. |
| `rateio_frete` | numeric(10,2) | não | 0.00 |  | Parte do frete atribuída ao item (proporcional ao valor). |
| `rateio_seguro` | numeric(10,2) | não | 0.00 |  | Parte do seguro atribuída ao item. |
| `rateio_outras` | numeric(10,2) | não | 0.00 |  | Parte das outras despesas atribuída ao item. |
| `custo_final` | numeric(10,2) | não | 0.00 |  | Custo unitário com rateios e desconto. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `notas_entrada`

Notas fiscais de entrada (compra). Confirmar soma estoque e gera contas a pagar.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK | Número da nota. |
| `serie` | character varying(3) | não |  | PK | Série. |
| `modelo` | character varying(2) | não |  | PK | Modelo da nota (ex.: 55). |
| `id_fornecedor` | integer | não |  | PK FK → `fornecedores` | Fornecedor. |
| `data_emissao` | date | não | CURRENT_DATE |  | Data de emissão. |
| `data_chegada` | date | sim |  |  | Data de chegada da mercadoria. |
| `tipo_frete` | character(3) | não |  |  | Modalidade do frete (CIF/FOB). |
| `valor_produtos` | numeric(10,2) | não | 0.00 |  | Soma dos itens. |
| `valor_frete` | numeric(10,2) | não | 0.00 |  | Valor do frete. |
| `valor_seguro` | numeric(10,2) | não | 0.00 |  | Valor do seguro. |
| `outras_despesas` | numeric(10,2) | não | 0.00 |  | Outras despesas acessórias. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_total` | numeric(10,2) | não | 0.00 |  | Valor total. |
| `id_condicao_pagamento` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `id_transportador` | integer | sim |  | FK → `transportadores` | Referência a transportadores. |
| `placa_veiculo` | character varying(11) | sim |  |  | Placa do veículo. |
| `observacoes` | text | sim |  |  | Observações. |
| `situacao` | character varying(20) | sim | 'PENDENTE'::character varying |  | PENDENTE, CONFERIDA (confirmada) ou CANCELADA. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `motivo_cancelamento` | character varying(150) | sim |  |  | Motivo informado ao cancelar. |
| `numero_compra` | integer | sim |  | FK → `compras` | Pedido de compra de origem, quando a nota veio de um pedido. |

### `produtos_nf_entrada`

Itens da nota de entrada, com rateio de frete/seguro/outras e custo final.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `notas_entrada` | Número da nota. |
| `serie` | character varying(3) | não |  | PK FK → `notas_entrada` | Série. |
| `modelo` | character varying(2) | não |  | PK FK → `notas_entrada` | Modelo da nota. |
| `id_fornecedor` | integer | não |  | PK FK → `notas_entrada` | Fornecedor. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | numeric(12,3) | não |  |  | Quantidade. |
| `valor_unitario` | numeric(10,2) | não |  |  | Valor unitário. |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `rateio_frete` | numeric(10,2) | não |  |  | Parte do frete da nota atribuída ao item (proporcional ao valor). |
| `rateio_seguro` | numeric(10,2) | não |  |  | Parte do seguro atribuída ao item. |
| `rateio_outras` | numeric(10,2) | não |  |  | Parte das outras despesas atribuída ao item. |
| `custo_final` | numeric(10,2) | não |  |  | Custo unitário com rateios e desconto; é o que entra no custo médio. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `desconto_percentual` | numeric(10,2) | não | 0.00 |  | Desconto do item (%). |
| `desconto_valor` | numeric(10,2) | não | 0.00 |  | Desconto do item em reais. |

### `notas_saida`

Notas de saída (produtos) e notas de serviço. Confirmar gera contas a receber.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK | Número da nota (gerado ao gravar). |
| `serie` | character varying(3) | não |  | PK | Série. |
| `modelo` | character varying(2) | não |  | PK | Modelo da nota (55 produto, SE serviço). |
| `id_cliente` | integer | não |  | PK FK → `clientes` | Referência a clientes. |
| `data_emissao` | date | não | CURRENT_DATE |  | Data de emissão. |
| `data_saida` | date | sim |  |  | Data de saída da mercadoria. |
| `tipo_frete` | character(3) | não |  |  | Modalidade do frete (CIF/FOB). |
| `valor_produtos` | numeric(10,2) | não | 0.00 |  | Soma dos itens. |
| `valor_frete` | numeric(10,2) | não | 0.00 |  | Valor do frete. |
| `valor_seguro` | numeric(10,2) | não | 0.00 |  | Valor do seguro. |
| `outras_despesas` | numeric(10,2) | não | 0.00 |  | Outras despesas acessórias. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_total` | numeric(10,2) | não | 0.00 |  | Valor total. |
| `id_condicao_pagamento` | integer | sim |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |
| `id_transportador` | integer | sim |  | FK → `transportadores` | Referência a transportadores. |
| `placa_veiculo` | character varying(11) | sim |  |  | Placa do veículo. |
| `observacoes` | text | sim |  |  | Observações. |
| `situacao` | character varying(20) | sim | 'PENDENTE'::character varying |  | PENDENTE, CONFERIDA (confirmada) ou CANCELADA. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `motivo_cancelamento` | character varying(150) | sim |  |  | Motivo informado ao cancelar. |
| `tipo_nota` | character varying(10) | não | 'PRODUTO'::character varying |  | PRODUTO (nota de saída) ou SERVICO (nota de serviço). |
| `numero_os` | integer | sim |  | FK → `ordem_servicos` | OS de origem, quando a nota foi gerada a partir de uma OS. |

Índices únicos: `ux_notas_saida_os_tipo`.

### `produtos_nf_saida`

Itens de produto da nota de saída (baixam o estoque).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `notas_saida` | Número da nota. |
| `serie` | character varying(3) | não |  | PK FK → `notas_saida` | Série. |
| `modelo` | character varying(2) | não |  | PK FK → `notas_saida` | Modelo da nota. |
| `id_cliente` | integer | não |  | PK FK → `notas_saida` | Referência a notas saida. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | numeric(12,3) | não |  |  | Quantidade. |
| `valor_unitario` | numeric(10,2) | não |  |  | Valor unitário. |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `rateio_frete` | numeric(10,2) | não |  |  | Parte do frete atribuída ao item (proporcional ao valor). |
| `rateio_seguro` | numeric(10,2) | não |  |  | Parte do seguro atribuída ao item. |
| `rateio_outras` | numeric(10,2) | não |  |  | Parte das outras despesas atribuída ao item. |
| `custo_final` | numeric(10,2) | não |  |  | Custo unitário com rateios e desconto. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `desconto_percentual` | numeric(8,4) | não | 0 |  | Desconto do item (%). |
| `desconto_valor` | numeric(12,2) | não | 0 |  | Desconto do item em reais. |

### `servicos_nf_saida`

Itens de serviço da nota de serviço (não mexem no estoque).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `notas_saida` | Número da nota. |
| `serie` | character varying(3) | não |  | PK FK → `notas_saida` | Série. |
| `modelo` | character varying(2) | não |  | PK FK → `notas_saida` | Modelo da nota. |
| `id_cliente` | integer | não |  | PK FK → `notas_saida` | Referência a notas saida. |
| `id_servico` | integer | não |  | PK FK → `servicos` | Referência a servicos. |
| `quantidade` | numeric(12,3) | não |  |  | Quantidade. |
| `valor_unitario` | numeric(10,2) | não |  |  | Valor unitário. |
| `desconto_percentual` | numeric(8,4) | não | 0 |  | Desconto do item (%). |
| `desconto_valor` | numeric(12,2) | não | 0 |  | Desconto do item em reais. |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `nfes`

Dados de NF-e (estrutura reservada para importação de XML; ainda sem uso).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK | Número da nota. |
| `serie` | character varying(3) | não |  | PK | Série. |
| `modelo` | character varying(2) | não |  | PK | Modelo da nota. |
| `id_fornecedor` | integer | sim |  | FK → `fornecedores` | Fornecedor. |
| `pagina` | integer | sim |  |  | Página do DANFE. |
| `nat_operacao` | character varying(50) | sim |  |  | Natureza da operação. |
| `protocolo_acesso` | character varying(15) | sim |  |  | Protocolo de autorização. |
| `data_hora_protocolo` | timestamp without time zone | sim |  |  | Data e hora da autorização. |
| `chave_acesso` | character varying(44) | sim |  |  | Chave de acesso da NF-e (44 dígitos). |
| `data_emissao` | date | sim |  |  | Data de emissão. |
| `data_hora_entrada` | timestamp without time zone | sim |  |  | Data e hora da entrada. |
| `base_calc_icms` | numeric(12,2) | sim | 0.00 |  | Base de cálculo do ICMS. |
| `valor_icms` | numeric(12,2) | sim | 0.00 |  | Valor do ICMS. |
| `base_calc_icms_sub` | numeric(12,2) | sim | 0.00 |  | Base de cálculo do ICMS-ST. |
| `valor_icms_sub` | numeric(12,2) | sim | 0.00 |  | Valor do ICMS-ST. |
| `valor_frete` | numeric(12,2) | sim | 0.00 |  | Valor do frete. |
| `valor_seguro` | numeric(12,2) | sim | 0.00 |  | Valor do seguro. |
| `desconto` | numeric(12,2) | sim | 0.00 |  | Desconto. |
| `outras_despesas` | numeric(12,2) | sim | 0.00 |  | Outras despesas acessórias. |
| `valor_ipi` | numeric(12,2) | sim | 0.00 |  | Valor do IPI. |
| `id_transportador` | integer | sim |  | FK → `transportadores` | Referência a transportadores. |
| `frete_por_conta` | character varying(20) | sim |  |  | Responsável pelo frete. |
| `id_veiculo` | integer | sim |  | FK → `veiculos` | Referência a veiculos. |
| `quantidade` | integer | sim |  |  | Quantidade. |
| `especie` | character varying(15) | sim |  |  | Espécie dos volumes. |
| `marca` | character varying(20) | sim |  |  | Marca (texto). |
| `peso_bruto` | numeric(10,2) | sim | 0.00 |  | Peso bruto. |
| `peso_liquido` | numeric(10,2) | sim | 0.00 |  | Peso líquido. |
| `inf_complementar` | text | sim |  |  | Informações complementares. |
| `ativo` | boolean | sim | true |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `prod_nfes`

Itens de NF-e (estrutura reservada; ainda sem uso).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `nfes` | Número da nota. |
| `serie` | character varying(3) | não |  | PK FK → `nfes` | Série. |
| `modelo` | character varying(2) | não |  | PK FK → `nfes` | Modelo da nota. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `csosn` | character varying(10) | sim |  |  | CSOSN do item. |
| `cfop` | character varying(10) | sim |  |  | CFOP do item. |
| `quantidade` | numeric(10,2) | sim | 0.00 |  | Quantidade. |
| `valor_unitario` | numeric(12,2) | sim | 0.00 |  | Valor unitário. |
| `desconto` | numeric(12,2) | sim | 0.00 |  | Desconto. |
| `base_calc_icms` | numeric(12,2) | sim | 0.00 |  | Base de cálculo do ICMS. |
| `valor_icms` | numeric(12,2) | sim | 0.00 |  | Valor do ICMS. |
| `valor_ipi` | numeric(12,2) | sim | 0.00 |  | Valor do IPI. |
| `aliq_icms` | numeric(10,2) | sim | 0.00 |  | Alíquota do ICMS (%). |
| `aliq_ipi` | numeric(10,2) | sim | 0.00 |  | Alíquota do IPI (%). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

## Estoque

### `movimentos_estoque_entrada`

Entradas de estoque geradas pelas notas de entrada, com saldo e custo médio antes/depois.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `notas_entrada` | Número da nota. |
| `modelo` | character varying(2) | não |  | PK FK → `notas_entrada` | Modelo da nota. |
| `serie` | character varying(3) | não |  | PK FK → `notas_entrada` | Série. |
| `id_fornecedor` | integer | não |  | PK FK → `notas_entrada` | Fornecedor. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | numeric(12,3) | não |  |  | Quantidade. |
| `custo_unitario` | numeric(12,4) | não |  |  | Custo unitário do movimento. |
| `valor_total` | numeric(12,2) | não |  |  | Valor total. |
| `saldo_anterior` | numeric(12,3) | não |  |  | Saldo do produto antes do movimento. |
| `saldo_posterior` | numeric(12,3) | não |  |  | Saldo do produto depois do movimento. |
| `custo_medio_anterior` | numeric(12,4) | não |  |  | Custo médio antes do movimento (usado para desfazer). |
| `custo_medio_posterior` | numeric(12,4) | não |  |  | Custo médio depois do movimento. |
| `data_movimento` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora do movimento. |
| `observacao` | character varying(100) | sim |  |  | Observação. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `movimentos_estoque_saida`

Saídas de estoque geradas pelas notas de saída.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `numero` | character varying(9) | não |  | PK FK → `notas_saida` | Número da nota. |
| `modelo` | character varying(2) | não |  | PK FK → `notas_saida` | Modelo da nota. |
| `serie` | character varying(3) | não |  | PK FK → `notas_saida` | Série. |
| `id_cliente` | integer | não |  | PK FK → `notas_saida` | Referência a notas saida. |
| `id_produto` | integer | não |  | PK FK → `produtos` | Produto. |
| `quantidade` | numeric(12,3) | não |  |  | Quantidade. |
| `custo_unitario` | numeric(12,4) | não |  |  | Custo unitário do movimento. |
| `valor_total` | numeric(12,2) | não |  |  | Valor total. |
| `saldo_anterior` | numeric(12,3) | não |  |  | Saldo do produto antes do movimento. |
| `saldo_posterior` | numeric(12,3) | não |  |  | Saldo do produto depois do movimento. |
| `custo_medio_anterior` | numeric(12,4) | não |  |  | Custo médio antes do movimento (usado para desfazer). |
| `custo_medio_posterior` | numeric(12,4) | não |  |  | Custo médio depois do movimento. |
| `data_movimento` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora do movimento. |
| `observacao` | character varying(100) | sim |  |  | Observação. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `movimento_estoque` (view)

View: união das entradas e saídas, com a coluna tipo.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `tipo` | text | sim |  |  | ENTRADA ou SAIDA. |
| `numero` | character varying(9) | sim |  |  | Número da nota. |
| `modelo` | character varying(2) | sim |  |  | Modelo da nota. |
| `serie` | character varying(3) | sim |  |  | Série. |
| `id_parceiro` | integer | sim |  |  | Fornecedor (entrada) ou cliente (saída) do movimento. |
| `id_produto` | integer | sim |  |  | Produto. |
| `quantidade` | numeric(12,3) | sim |  |  | Quantidade. |
| `custo_unitario` | numeric(12,4) | sim |  |  | Custo unitário do movimento. |
| `valor_total` | numeric(12,2) | sim |  |  | Valor total. |
| `saldo_anterior` | numeric(12,3) | sim |  |  | Saldo do produto antes do movimento. |
| `saldo_posterior` | numeric(12,3) | sim |  |  | Saldo do produto depois do movimento. |
| `custo_medio_anterior` | numeric(12,4) | sim |  |  | Custo médio antes do movimento (usado para desfazer). |
| `custo_medio_posterior` | numeric(12,4) | sim |  |  | Custo médio depois do movimento. |
| `data_movimento` | timestamp without time zone | sim |  |  | Data e hora do movimento. |
| `observacao` | character varying(100) | sim |  |  | Observação. |

## Financeiro

### `contas_pagar`

Parcelas a pagar geradas pela confirmação da nota de entrada.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `nota_numero` | character varying(9) | não |  | PK FK → `notas_entrada` | Número da nota de origem. |
| `nota_serie` | character varying(3) | não |  | PK FK → `notas_entrada` | Série da nota de origem. |
| `nota_modelo` | character varying(2) | não |  | PK FK → `notas_entrada` | Modelo da nota de origem. |
| `id_fornecedor` | integer | não |  | PK FK → `fornecedores` | Fornecedor. |
| `numero_parcela` | integer | não |  | PK | Número da parcela. |
| `total_parcelas` | integer | não |  |  | Total de parcelas. |
| `valor_original` | numeric(10,2) | não |  |  | Valor da parcela. |
| `valor_pago` | numeric(10,2) | não | 0.00 |  | Valor já pago. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_juros` | numeric(10,2) | não | 0.00 |  | Juros em reais. |
| `valor_multa` | numeric(10,2) | não | 0.00 |  | Multa em reais. |
| `percentual_desconto` | numeric(10,2) | não | 0.00 |  | Desconto (%). |
| `percentual_juros` | numeric(10,2) | não | 0.00 |  | Juros (%). |
| `percentual_multa` | numeric(10,2) | não | 0.00 |  | Multa (%). |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `data_emissao` | date | não |  |  | Data de emissão. |
| `data_vencimento` | date | não |  |  | Data de vencimento. |
| `data_pagamento` | date | sim |  |  | Data em que foi paga. |
| `id_forma_pagamento` | integer | sim |  | FK → `formas_pagamentos` | Referência a formas pagamentos. |
| `situacao` | character varying(20) | não | 'PENDENTE'::character varying |  | PENDENTE, PAGA ou CANCELADA. |
| `observacoes` | text | sim |  |  | Observações. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `contas_pagar_avulsa`

Contas a pagar sem nota de entrada (despesas avulsas).

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `nota_numero` | character varying(9) | não |  | PK | Número da nota de origem. |
| `nota_serie` | character varying(3) | não |  | PK | Série da nota de origem. |
| `nota_modelo` | character varying(2) | não |  | PK | Modelo da nota de origem. |
| `id_fornecedor` | integer | não |  | PK FK → `fornecedores` | Fornecedor. |
| `numero_parcela` | integer | não |  | PK | Número da parcela. |
| `total_parcelas` | integer | não |  |  | Total de parcelas. |
| `valor_original` | numeric(10,2) | não |  |  | Valor da parcela. |
| `valor_pago` | numeric(10,2) | não | 0.00 |  | Valor já pago. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_juros` | numeric(10,2) | não | 0.00 |  | Juros em reais. |
| `valor_multa` | numeric(10,2) | não | 0.00 |  | Multa em reais. |
| `percentual_desconto` | numeric(10,2) | não | 0.00 |  | Desconto (%). |
| `percentual_juros` | numeric(10,2) | não | 0.00 |  | Juros (%). |
| `percentual_multa` | numeric(10,2) | não | 0.00 |  | Multa (%). |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `data_emissao` | date | não |  |  | Data de emissão. |
| `data_vencimento` | date | não |  |  | Data de vencimento. |
| `data_pagamento` | date | sim |  |  | Data em que foi paga. |
| `id_forma_pagamento` | integer | não |  | FK → `formas_pagamentos` | Referência a formas pagamentos. |
| `situacao` | character varying(20) | não | 'PENDENTE'::character varying |  | PENDENTE, PAGA ou CANCELADA (VENCIDA é exibida pela tela quando passa do vencimento). |
| `observacoes` | text | sim |  |  | Observações. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `id_condicao_pagamento` | integer | não |  | FK → `condicoes_pagamentos` | Referência a condicoes pagamentos. |

### `contas_receber`

Parcelas a receber geradas pela confirmação da nota de saída/serviço.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `nota_numero` | character varying(9) | não |  | PK FK → `notas_saida` | Número da nota de origem. |
| `nota_serie` | character varying(3) | não |  | PK FK → `notas_saida` | Série da nota de origem. |
| `nota_modelo` | character varying(2) | não |  | PK FK → `notas_saida` | Modelo da nota de origem. |
| `id_cliente` | integer | não |  | PK FK → `clientes` | Referência a clientes. |
| `numero_parcela` | integer | não |  | PK | Número da parcela. |
| `total_parcelas` | integer | não |  |  | Total de parcelas. |
| `valor_original` | numeric(10,2) | não |  |  | Valor da parcela. |
| `valor_recebido` | numeric(10,2) | não | 0.00 |  | Valor já recebido. |
| `valor_desconto` | numeric(10,2) | não | 0.00 |  | Desconto em reais. |
| `valor_juros` | numeric(10,2) | não | 0.00 |  | Juros em reais. |
| `valor_multa` | numeric(10,2) | não | 0.00 |  | Multa em reais. |
| `percentual_desconto` | numeric(10,2) | não | 0.00 |  | Desconto (%). |
| `percentual_juros` | numeric(10,2) | não | 0.00 |  | Juros (%). |
| `percentual_multa` | numeric(10,2) | não | 0.00 |  | Multa (%). |
| `valor_total` | numeric(10,2) | não |  |  | Valor total. |
| `data_emissao` | date | não | CURRENT_DATE |  | Data de emissão. |
| `data_vencimento` | date | não |  |  | Data de vencimento. |
| `data_recebimento` | date | sim |  |  | Data em que foi recebida. |
| `id_forma_pagamento` | integer | sim |  | FK → `formas_pagamentos` | Referência a formas pagamentos. |
| `situacao` | character varying(20) | não | 'PENDENTE'::character varying |  | PENDENTE, RECEBIDO ou CANCELADA. |
| `observacoes` | text | sim |  |  | Observações. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

## Segurança

### `usuarios`

Usuários do sistema. Senha guardada como hash BCrypt; login e e-mail em minúsculas.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_usuario` | integer | não | sequência | PK | Identificador. |
| `usuario` | character varying(30) | não |  |  | Login (minúsculas, único). |
| `email` | character varying(50) | não |  |  | E-mail (minúsculas, único). |
| `senha` | character varying(128) | não |  |  | Hash BCrypt da senha (nunca a senha em texto). |
| `ativo` | boolean | sim | true |  | Registro ativo (inativos não aparecem nas pesquisas de seleção). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |
| `id_funcionario` | integer | sim |  | FK → `funcionarios` | Funcionário vinculado ao usuário (opcional). |

Índices únicos: `usuarios_email_key`, `usuarios_usuario_key`.

### `modulos`

Módulos (telas) com permissão. Preenchida pelo sistema ao iniciar.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_modulo` | integer | não | sequência | PK | Identificador. |
| `modulo` | character varying(20) | não |  |  | Nome do módulo (ex.: CLIENTES), igual ao de Seguranca/ModulosSistema.cs. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `modulos_modulo_key`.

### `permissoes_usuarios`

Permissões de cada usuário em cada módulo.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_usuario` | integer | não |  | PK FK → `usuarios` | Referência a usuarios. |
| `id_modulo` | integer | não |  | PK FK → `modulos` | Referência a modulos. |
| `pode_pesquisar` | boolean | não | false |  | Pode abrir a tela e consultar. |
| `pode_incluir` | boolean | não | false |  | Pode incluir registros. |
| `pode_editar` | boolean | não | false |  | Pode alterar (inclui confirmar notas e pagar/receber contas). |
| `pode_deletar` | boolean | não | false |  | Pode excluir registros. |
| `pode_cancelar` | boolean | não | false |  | Pode cancelar notas e contas avulsas. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `historico_permissoes`

Histórico (somente inclusão) das alterações de usuários e permissões.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_historico` | integer | não |  | PK | Identificador. |
| `id_usuario` | integer | não |  | FK → `usuarios` | Referência a usuarios. |
| `acao` | character varying(10) | não |  |  | CADASTRO, ALTERACAO ou SENHA. |
| `alteracoes` | text | não |  |  | Resumo do que mudou (uma linha por alteração). |
| `permissoes_antes` | jsonb | sim |  |  | Permissões antes da alteração (JSON). |
| `permissoes_depois` | jsonb | sim |  |  | Permissões depois da alteração (JSON). |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

## Controle do banco

### `schemaversions`

Migrações aplicadas (DbUp): uma linha por script de Migracoes/, com a data em que rodou. Mantida pelo comando "migrar", não pela aplicação.

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `schemaversionsid` | integer | não | sequência | PK |  |
| `scriptname` | character varying(255) | não |  |  |  |
| `applied` | timestamp without time zone | não |  |  |  |

## Outros

### `clientes_emails`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_cliente` | integer | não |  | PK FK → `clientes` | Referência a clientes. |
| `sequencia` | smallint | não |  | PK |  |
| `email` | character varying(50) | não |  |  | E-mail. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_clientes_emails_email`, `ux_clientes_emails_principal`.

### `clientes_telefones`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_cliente` | integer | não |  | PK FK → `clientes` | Referência a clientes. |
| `sequencia` | smallint | não |  | PK |  |
| `fone` | character varying(15) | não |  |  | Telefone, só dígitos. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_clientes_telefones_fone`, `ux_clientes_telefones_principal`.

### `defeitos_procedimentos`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_defeito` | integer | não |  | PK FK → `defeitos` | Referência a defeitos. |
| `id_procedimento` | integer | não |  | PK FK → `procedimentos` | Referência a procedimentos. |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

### `fornecedores_emails`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_fornecedor` | integer | não |  | PK FK → `fornecedores` | Fornecedor. |
| `sequencia` | smallint | não |  | PK |  |
| `email` | character varying(50) | não |  |  | E-mail. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_fornecedores_emails_email`, `ux_fornecedores_emails_principal`.

### `fornecedores_telefones`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_fornecedor` | integer | não |  | PK FK → `fornecedores` | Fornecedor. |
| `sequencia` | smallint | não |  | PK |  |
| `fone` | character varying(15) | não |  |  | Telefone, só dígitos. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_fornecedores_telefones_fone`, `ux_fornecedores_telefones_principal`.

### `recuperacao_senha`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_recuperacao` | integer | não |  | PK | Identificador. |
| `id_usuario` | integer | não |  | FK → `usuarios` | Referência a usuarios. |
| `token_hash` | character(64) | não |  |  |  |
| `expira_em` | timestamp without time zone | não |  |  |  |
| `usado_em` | timestamp without time zone | sim |  |  |  |
| `invalidado_em` | timestamp without time zone | sim |  |  |  |
| `ip_solicitante` | character varying(45) | sim |  |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `uq_recuperacao_senha_token`.

### `transportadores_emails`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_transportador` | integer | não |  | PK FK → `transportadores` | Referência a transportadores. |
| `sequencia` | smallint | não |  | PK |  |
| `email` | character varying(50) | não |  |  | E-mail. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_transportadores_emails_email`, `ux_transportadores_emails_principal`.

### `transportadores_telefones`

| Coluna | Tipo | Nulo | Padrão | Chave | Descrição |
|---|---|---|---|---|---|
| `id_transportador` | integer | não |  | PK FK → `transportadores` | Referência a transportadores. |
| `sequencia` | smallint | não |  | PK |  |
| `fone` | character varying(15) | não |  |  | Telefone, só dígitos. |
| `tipo` | character varying(20) | não | 'COMERCIAL'::character varying |  |  |
| `contato` | character varying(30) | sim |  |  |  |
| `principal` | boolean | não | false |  |  |
| `data_criacao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da inclusão (trigger de auditoria). |
| `data_ultima_alteracao` | timestamp without time zone | não | CURRENT_TIMESTAMP |  | Data e hora da última alteração (trigger de auditoria). |
| `id_usuario_ultima_alteracao` | integer | sim |  |  | Usuário da última alteração (preenchido pelo trigger de auditoria). |

Índices únicos: `ux_transportadores_telefones_fone`, `ux_transportadores_telefones_principal`.

