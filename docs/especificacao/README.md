# Especificação de Requisitos — KERP (SistemaKaneko)

Este diretório reúne a especificação do **KERP**, o sistema de gestão da assistência técnica de informática
Kaneko: cadastros, ordem de serviço, compras, notas fiscais de entrada/saída/serviço, estoque, contas a pagar e
a receber, usuários e permissões. É um projeto acadêmico (Estágio II) organizado como Documento de Visão e
Especificação de Requisitos orientada a Casos de Uso.

O comportamento descrito aqui é o que está implementado. Onde o texto cita uma regra de negócio, a mensagem
entre aspas é a mesma que o sistema mostra.

---

## Índice

| # | Documento | Descrição |
|---|-----------|-----------|
| 01 | [Introdução](01-introducao.md) | Finalidade, escopo (dentro e fora), definições e a empresa. |
| 02 | [Análise de Negócio](02-analise-negocio.md) | Processos da assistência técnica, problemas e necessidades que justificam o sistema. |
| 03 | [Diagrama Entidade-Relacionamento](03-der.md) | Modelo de dados por área, em Mermaid `erDiagram`. |
| 04 | [Requisitos Funcionais](04-requisitos-funcionais.md) | Catálogo dos RF e rastreabilidade para os casos de uso. |
| 05 | [Casos de Uso](05-casos-de-uso/) | Casos de uso por bloco funcional (subitens abaixo). |
| 05.1 | [Cadastros](05-casos-de-uso/cadastros.md) | Localização, pessoas, produtos, serviços, pagamento e cadastros da OS (UC0xx). |
| 05.2 | [Ordem de Serviço](05-casos-de-uso/ordem-servico.md) | Abertura, parte técnica, fechamento e faturamento da OS (UC1xx). |
| 05.3 | [Compras e Fiscal](05-casos-de-uso/compras-fiscal.md) | Pedido de compra, notas de entrada, saída e serviço (UC2xx). |
| 05.4 | [Financeiro](05-casos-de-uso/financeiro.md) | Contas a pagar, a receber e contas avulsas (UC3xx). |
| 05.5 | [Segurança](05-casos-de-uso/seguranca.md) | Login, usuários, permissões, histórico e troca de senha (UC4xx). |
| 06 | [Telas](06-telas.md) | Organização do menu, padrões de interface e descrição das telas. |
| 07 | [Dicionário de Dados](07-dicionario-de-dados.md) | Tabela a tabela: colunas, tipos, chaves e descrições (gerado do banco). |
| 08 | [Diagramas de Classe](08-diagramas-classe.md) | Modelo de domínio e camadas da aplicação, em Mermaid `classDiagram`. |
| 09 | [Diagramas de Sequência](09-diagramas-sequencia.md) | Fluxos principais entre tela, repositório e banco, em Mermaid `sequenceDiagram`. |
| 10 | [Requisitos Não Funcionais](10-requisitos-nao-funcionais.md) | Segurança, integridade, desempenho, usabilidade, manutenção. |
| 11 | [Máquinas de Estados](11-maquinas-de-estados.md) | Ciclo de vida de notas, contas, compras e OS, em Mermaid `stateDiagram`. |

---

## Rastreabilidade dos fluxos principais

| Fluxo | Requisito e caso de uso | Sequência | Estados | Testes automáticos |
|---|---|---|---|---|
| Compra → Nota de Entrada → estoque e contas a pagar | [RF 21–23](04-requisitos-funcionais.md#compras-e-fiscal), [UC202–UC204](05-casos-de-uso/compras-fiscal.md#uc202--lançar-nota-de-entrada) | [9.1](09-diagramas-sequencia.md#91-confirmar-nota-de-entrada-uc203) | [11.1](11-maquinas-de-estados.md#111-nota-de-entrada-e-nota-de-saída) | `NotaEntradaTestes` |
| Venda → Nota de Saída → baixa de estoque e contas a receber | [RF 24–26](04-requisitos-funcionais.md#compras-e-fiscal), [UC205–UC206](05-casos-de-uso/compras-fiscal.md#uc205--emitir-nota-de-saída-de-produtos) | [9.2](09-diagramas-sequencia.md#92-faturar-uma-os-uc104--uc207) | [11.1](11-maquinas-de-estados.md#111-nota-de-entrada-e-nota-de-saída) | `NotaSaidaTestes` |
| OS → Nota de Serviço | [RF 13–16](04-requisitos-funcionais.md#ordem-de-serviço), [UC101–UC104](05-casos-de-uso/ordem-servico.md) | [9.2](09-diagramas-sequencia.md#92-faturar-uma-os-uc104--uc207) | [11.3](11-maquinas-de-estados.md#113-ordem-de-serviço) | `SituacaoOsTestes` |
| Pagamento e recebimento | [RF 27–30](04-requisitos-funcionais.md#financeiro), [UC301–UC305](05-casos-de-uso/financeiro.md) | [9.3](09-diagramas-sequencia.md#93-pagar-uma-parcela-uc301) | [11.2](11-maquinas-de-estados.md#112-contas-a-pagar-e-a-receber) | `NotaEntradaTestes` |
| Login e permissões por tela | [RF 32–36](04-requisitos-funcionais.md#segurança), [UC401–UC405](05-casos-de-uso/seguranca.md) | [9.4](09-diagramas-sequencia.md#94-login-e-abertura-de-uma-tela-uc401--uc402) | — | `UsuariosTestes`, `PermissoesTestes` |
| Esqueceu a senha (link por e-mail) | [RF 38](04-requisitos-funcionais.md#segurança), [UC406](05-casos-de-uso/seguranca.md#uc406--recuperar-a-senha-por-e-mail) | [9.6](09-diagramas-sequencia.md#96-recuperar-a-senha-por-e-mail-uc406) | — | `RecuperacaoSenhaTestes` (unidade e integração) |

## Convenções

- **Casos de uso:** `UCxxx`, numerados por bloco: `0xx` Cadastros, `1xx` Ordem de Serviço, `2xx` Compras e Fiscal,
  `3xx` Financeiro, `4xx` Segurança.
- **Regras de negócio:** `RNxxx`, numeradas dentro de cada caso de uso.
- **Exceções:** `E1`, `E2`, ... com a **mensagem exata** mostrada ao usuário.
- **Diagramas:** todos em **Mermaid** (`erDiagram`, `classDiagram`, `sequenceDiagram`, `stateDiagram-v2`), que o
  GitHub desenha direto na página.
- **Modelo físico:** o banco é definido pelas migrações de `SistemaKaneko/Backend/Migracoes/` (só a estrutura, sem dados).
  O dicionário de dados é gerado do banco por
  `scripts/dicionario-de-dados.sql`.
