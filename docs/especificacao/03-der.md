# 03 — Diagrama Entidade-Relacionamento

O modelo foi dividido por área para os diagramas ficarem legíveis. Cada entidade mostra a chave e os atributos
principais; todos os campos, tipos e restrições estão no [Dicionário de Dados](07-dicionario-de-dados.md).

Convenções do modelo físico (PostgreSQL):

- Cadastros têm chave numérica sequencial `id_<entidade>`.
- Documentos fiscais e financeiros usam **chave natural composta**: a nota é identificada por
  `(numero, modelo, serie, fornecedor|cliente)`; a parcela acrescenta `numero_parcela`.
- Os filhos da OS são identificados por `(numero_os, id_...)`.
- Toda tabela tem `data_criacao`, `data_ultima_alteracao` e `id_usuario_ultima_alteracao`, preenchidos por trigger
  (omitidos nos diagramas).

## 3.1 Localização e pessoas

```mermaid
erDiagram
    PAISES ||--o{ ESTADOS : "tem"
    ESTADOS ||--o{ CIDADES : "tem"
    CIDADES ||--o{ CLIENTES : "endereço de"
    CIDADES ||--o{ FORNECEDORES : "endereço de"
    CIDADES ||--o{ FUNCIONARIOS : "endereço de"
    CIDADES ||--o{ TRANSPORTADORES : "endereço de"
    FUNCOES_FUNCIONARIOS ||--o{ FUNCIONARIOS : "função de"
    TRANSPORTADORES ||--o{ VEICULOS : "tem"
    ESTADOS ||--o{ VEICULOS : "emplacado em"
    MARCAS ||--o{ VEICULOS : "marca de"
    CONDICOES_PAGAMENTOS ||--o{ CLIENTES : "condição padrão"
    CONDICOES_PAGAMENTOS ||--o{ FORNECEDORES : "condição padrão"
    CLIENTES ||--o{ CLIENTES_TELEFONES : "telefones"
    CLIENTES ||--o{ CLIENTES_EMAILS : "e-mails"
    FORNECEDORES ||--o{ FORNECEDORES_TELEFONES : "telefones"
    FORNECEDORES ||--o{ FORNECEDORES_EMAILS : "e-mails"
    TRANSPORTADORES ||--o{ TRANSPORTADORES_TELEFONES : "telefones"
    TRANSPORTADORES ||--o{ TRANSPORTADORES_EMAILS : "e-mails"

    PAISES {
        int id_pais PK
        string pais
        string sigla
    }
    ESTADOS {
        int id_estado PK
        string estado
        string uf
        int id_pais FK
    }
    CIDADES {
        int id_cidade PK
        string cidade
        string ddd
        int id_estado FK
    }
    CLIENTES {
        int id_cliente PK
        string tipo_pessoa "PF ou PJ"
        string cliente
        string cpf_cnpj UK
        int id_cidade FK
        int id_condicao_pagamento FK
    }
    FORNECEDORES {
        int id_fornecedor PK
        string fornecedor
        string cpf_cnpj UK
        int id_cidade FK
        int id_condicao FK
    }
    FUNCIONARIOS {
        int id_funcionario PK
        string funcionario
        string cpf_cnpj UK
        int id_funcao_funcionario FK
    }
    FUNCOES_FUNCIONARIOS {
        int id_funcao_funcionario PK
        string funcao_funcionario
        decimal salario_base
    }
    TRANSPORTADORES {
        int id_transportador PK
        string transportador
        string cpf_cnpj UK
    }
    FORNECEDORES_TELEFONES {
        int id_fornecedor PK,FK
        int sequencia PK
        string fone "só dígitos, 10 ou 11"
        string tipo "COMERCIAL, RESIDENCIAL, CELULAR, WHATSAPP"
        string contato
        bool principal "um por fornecedor"
    }
    FORNECEDORES_EMAILS {
        int id_fornecedor PK,FK
        int sequencia PK
        string email "até 50, minúsculo"
        string tipo "COMERCIAL, FINANCEIRO, COMPRAS, VENDAS, PESSOAL"
        string contato
        bool principal "um por fornecedor"
    }
    VEICULOS {
        int id_veiculo PK
        string placa_veiculo UK
        int id_transportador FK
    }
    MARCAS {
        int id_marca PK
        string marca UK
    }
    CONDICOES_PAGAMENTOS {
        int id_condicao_pagamento PK
        string condicao_pagamento
    }
```

## 3.2 Produtos, serviços e pagamento

```mermaid
erDiagram
    MARCAS ||--o{ PRODUTOS : "marca de"
    CATEGORIAS_PRODUTOS ||--o{ PRODUTOS : "agrupa"
    MARCAS ||--o{ MODELOS : "tem"
    CATEGORIAS_SERVICOS ||--o{ SERVICOS : "agrupa"
    CONDICOES_PAGAMENTOS ||--|{ PARCELAS : "dividida em"
    FORMAS_PAGAMENTOS ||--o{ PARCELAS : "paga por"

    PRODUTOS {
        int id_produto PK
        string produto
        string unidade
        decimal preco_compra
        decimal preco_venda
        decimal saldo "só as notas alteram"
        decimal custo_medio "ponderado"
        int id_marca FK
        int id_categoria_produto FK
    }
    MODELOS {
        int id_modelo PK
        string modelo
        int id_marca FK
    }
    SERVICOS {
        int id_servico PK
        string servico UK
        decimal valor
        int id_categoria_servico FK
    }
    PROCEDIMENTOS {
        int id_procedimento PK
        string procedimento UK
    }
    CONDICOES_PAGAMENTOS {
        int id_condicao_pagamento PK
        string condicao_pagamento UK
        int numero_parcela
        decimal percentual_juro
        decimal percentual_multa
        decimal percentual_desconto
    }
    PARCELAS {
        int id_condicao_pagamento PK, FK
        int numero_parcela PK
        decimal percentual "soma 100"
        int dias
        int id_forma_pagamento FK
    }
    FORMAS_PAGAMENTOS {
        int id_forma_pagamento PK
        string forma_pagamento UK
    }
```

## 3.3 Ordem de serviço

```mermaid
erDiagram
    CLIENTES ||--o{ ORDEM_SERVICOS : "dono do aparelho"
    APARELHOS ||--o{ ORDEM_SERVICOS : "tipo do aparelho"
    SITUACOES_OS ||--o{ ORDEM_SERVICOS : "situação"
    FUNCIONARIOS ||--o{ ORDEM_SERVICOS : "atendente"
    ORDEM_SERVICOS ||--o{ DEFEITOS_OS : "defeitos relatados"
    DEFEITOS ||--o{ DEFEITOS_OS : ""
    TIPOS_DEFEITOS ||--o{ DEFEITOS : "classifica"
    DEFEITOS ||--o{ DEFEITOS_PROCEDIMENTOS : "procedimentos sugeridos"
    PROCEDIMENTOS ||--o{ DEFEITOS_PROCEDIMENTOS : ""
    ORDEM_SERVICOS ||--o{ SERVICOS_OS : "serviços"
    SERVICOS ||--o{ SERVICOS_OS : ""
    FUNCIONARIOS ||--o{ SERVICOS_OS : "técnico"
    ORDEM_SERVICOS ||--o{ PRODUTOS_OS : "peças"
    PRODUTOS ||--o{ PRODUTOS_OS : ""
    ORDEM_SERVICOS ||--o{ PROCEDIMENTOS_OS : "procedimentos"
    PROCEDIMENTOS ||--o{ PROCEDIMENTOS_OS : ""
    ORDEM_SERVICOS ||--o{ EQUIPAMENTOS_OS : "componentes"
    PRODUTOS ||--o{ EQUIPAMENTOS_OS : ""
    ORDEM_SERVICOS |o--o{ NOTAS_SAIDA : "faturada em"

    ORDEM_SERVICOS {
        int numero_os PK
        date data_atendimento
        date data_inicio_servico
        timestamp data_hora_fim
        string solicitante
        string modelo_aparelho
        string anotacoes
        decimal valor
        int id_cliente FK
        int id_aparelho FK
        int id_situacao_os FK
        int id_funcionario FK
    }
    SITUACOES_OS {
        int id_situacao_os PK
        string situacao_os "o nome define fechada/cancelada"
    }
    SERVICOS_OS {
        int numero_os PK, FK
        int id_servico PK, FK
        int quantidade
        decimal vlr_unit
        decimal desconto_valor
    }
    PRODUTOS_OS {
        int numero_os PK, FK
        int id_produto PK, FK
        int quantidade
        decimal vlr_unit
        string aprovado "APROVADO entra na nota"
    }
    NOTAS_SAIDA {
        string numero PK
        int numero_os FK
        string tipo_nota
    }
```

## 3.4 Compras, notas fiscais e estoque

```mermaid
erDiagram
    FORNECEDORES ||--o{ COMPRAS : "pedido a"
    COMPRAS ||--|{ PRODUTOS_COMPRAS : "itens"
    COMPRAS |o--o{ NOTAS_ENTRADA : "recebida por"
    FORNECEDORES ||--o{ NOTAS_ENTRADA : "emite"
    NOTAS_ENTRADA ||--|{ PRODUTOS_NF_ENTRADA : "itens"
    CLIENTES ||--o{ NOTAS_SAIDA : "recebe"
    NOTAS_SAIDA ||--o{ PRODUTOS_NF_SAIDA : "itens de produto"
    NOTAS_SAIDA ||--o{ SERVICOS_NF_SAIDA : "itens de serviço"
    PRODUTOS ||--o{ PRODUTOS_NF_ENTRADA : ""
    PRODUTOS ||--o{ PRODUTOS_NF_SAIDA : ""
    SERVICOS ||--o{ SERVICOS_NF_SAIDA : ""
    TRANSPORTADORES ||--o{ NOTAS_ENTRADA : "transporta"
    TRANSPORTADORES ||--o{ NOTAS_SAIDA : "transporta"
    NOTAS_ENTRADA ||--o{ MOVIMENTOS_ESTOQUE_ENTRADA : "gera ao confirmar"
    NOTAS_SAIDA ||--o{ MOVIMENTOS_ESTOQUE_SAIDA : "gera ao confirmar"
    PRODUTOS ||--o{ MOVIMENTOS_ESTOQUE_ENTRADA : ""
    PRODUTOS ||--o{ MOVIMENTOS_ESTOQUE_SAIDA : ""

    COMPRAS {
        int numero_compra PK
        date data_compra
        date data_previsao_entrega
        string situacao
        int id_fornecedor FK
    }
    NOTAS_ENTRADA {
        string numero PK
        string modelo PK
        string serie PK
        int id_fornecedor PK, FK
        date data_emissao
        decimal valor_frete
        decimal valor_seguro
        decimal outras_despesas
        decimal valor_total
        string situacao "PENDENTE CONFERIDA CANCELADA"
        int numero_compra FK
        int id_condicao_pagamento FK
    }
    PRODUTOS_NF_ENTRADA {
        string numero PK, FK
        int id_produto PK, FK
        decimal quantidade
        decimal valor_unitario
        decimal rateio_frete
        decimal custo_final
    }
    NOTAS_SAIDA {
        string numero PK
        string modelo PK
        string serie PK
        int id_cliente PK, FK
        string tipo_nota "PRODUTO ou SERVICO"
        int numero_os FK
        decimal valor_total
        string situacao
    }
    PRODUTOS_NF_SAIDA {
        string numero PK, FK
        int id_produto PK, FK
        decimal quantidade
        decimal valor_unitario
    }
    SERVICOS_NF_SAIDA {
        string numero PK, FK
        int id_servico PK, FK
        decimal quantidade
        decimal valor_unitario
    }
    MOVIMENTOS_ESTOQUE_ENTRADA {
        int id_produto FK
        decimal quantidade
        decimal custo_unitario
        decimal saldo_anterior
        decimal saldo_posterior
        decimal custo_medio_anterior
        decimal custo_medio_posterior
    }
    MOVIMENTOS_ESTOQUE_SAIDA {
        int id_produto FK
        decimal quantidade
        decimal saldo_anterior
        decimal saldo_posterior
    }
```

A view `movimento_estoque` une as duas tabelas de movimentos, com a coluna `tipo` (ENTRADA/SAIDA).

## 3.5 Financeiro

```mermaid
erDiagram
    NOTAS_ENTRADA ||--o{ CONTAS_PAGAR : "gera ao confirmar"
    FORNECEDORES ||--o{ CONTAS_PAGAR : "credor"
    FORNECEDORES ||--o{ CONTAS_PAGAR_AVULSA : "credor"
    CONDICOES_PAGAMENTOS ||--o{ CONTAS_PAGAR_AVULSA : "parcelamento"
    NOTAS_SAIDA ||--o{ CONTAS_RECEBER : "gera ao confirmar"
    CLIENTES ||--o{ CONTAS_RECEBER : "devedor"
    FORMAS_PAGAMENTOS ||--o{ CONTAS_PAGAR : "paga por"
    FORMAS_PAGAMENTOS ||--o{ CONTAS_PAGAR_AVULSA : "paga por"
    FORMAS_PAGAMENTOS ||--o{ CONTAS_RECEBER : "recebida por"

    CONTAS_PAGAR {
        string nota_numero PK, FK
        string nota_modelo PK, FK
        string nota_serie PK, FK
        int id_fornecedor PK, FK
        int numero_parcela PK
        decimal valor_original
        decimal valor_pago
        date data_vencimento
        date data_pagamento
        string situacao "PENDENTE PAGA CANCELADA"
    }
    CONTAS_PAGAR_AVULSA {
        string nota_numero PK
        int id_fornecedor PK, FK
        int numero_parcela PK
        decimal valor_original
        decimal percentual_juros
        decimal percentual_multa
        date data_vencimento
        string situacao
    }
    CONTAS_RECEBER {
        string nota_numero PK, FK
        int id_cliente PK, FK
        int numero_parcela PK
        decimal valor_original
        decimal valor_recebido
        date data_vencimento
        string situacao "PENDENTE RECEBIDO CANCELADA"
    }
```

## 3.6 Segurança

```mermaid
erDiagram
    FUNCIONARIOS |o--o{ USUARIOS : "vinculado a"
    USUARIOS ||--o{ PERMISSOES_USUARIOS : "tem"
    MODULOS ||--o{ PERMISSOES_USUARIOS : "libera"
    USUARIOS ||--o{ HISTORICO_PERMISSOES : "alterações"
    USUARIOS ||--o{ RECUPERACAO_SENHA : "pedidos de nova senha"

    USUARIOS {
        int id_usuario PK
        string usuario UK "minúsculas"
        string email UK
        string senha "hash BCrypt"
        bool ativo
        int id_funcionario FK
    }
    MODULOS {
        int id_modulo PK
        string modulo UK "ex.: CLIENTES"
    }
    PERMISSOES_USUARIOS {
        int id_usuario PK, FK
        int id_modulo PK, FK
        bool pode_pesquisar
        bool pode_incluir
        bool pode_editar
        bool pode_deletar
        bool pode_cancelar
    }
    HISTORICO_PERMISSOES {
        int id_historico PK
        int id_usuario FK
        string acao "CADASTRO ALTERACAO SENHA"
        text alteracoes
        jsonb permissoes_antes
        jsonb permissoes_depois
    }
    RECUPERACAO_SENHA {
        int id_recuperacao PK
        int id_usuario FK
        string token_hash UK "SHA-256 do token"
        timestamp expira_em
        timestamp usado_em
        timestamp invalidado_em
        string ip_solicitante
    }
```

## 3.7 Estruturas reservadas

`nfes` e `prod_nfes` guardam os dados de uma NF-e (chave de acesso, protocolo, impostos). Existem no banco para a
futura importação do XML do fornecedor e ainda não são usadas pelo sistema.
