# 01 — Introdução

## 1.1 Finalidade

Este documento especifica o **KERP**, sistema de gestão desenvolvido para a assistência técnica de informática
Kaneko. Ele descreve o que o sistema faz (requisitos funcionais e casos de uso), como os dados são organizados
(DER e dicionário de dados), como as partes conversam (diagramas de classe, sequência e estados) e quais atributos
de qualidade são exigidos (requisitos não funcionais).

Público: professor orientador e banca do Estágio II, equipe de desenvolvimento e o dono da empresa, que valida as
regras de negócio.

## 1.2 Escopo

### Dentro do escopo

| Área | O que o sistema faz |
|---|---|
| Cadastros | Países, estados, cidades, clientes, fornecedores, transportadoras e veículos, funções e funcionários, marcas, modelos, categorias, produtos, serviços, procedimentos, aparelhos, tipos de defeito, defeitos, situações de OS, formas e condições de pagamento. |
| Ordem de serviço | Abertura (atendimento no balcão), parte técnica (serviços, peças, procedimentos, dados do equipamento), fechamento e faturamento. |
| Compras e fiscal | Pedido de compra, nota de entrada (com rateio de frete/seguro/despesas), nota de saída de produtos e nota de serviço — inclusive geradas a partir de uma OS. |
| Estoque | Saldo e custo médio ponderado por produto, movidos só pela confirmação e cancelamento das notas, com histórico de movimentos. |
| Financeiro | Contas a pagar (geradas pela nota de entrada), contas a pagar avulsas, contas a receber (geradas pelas notas de saída e serviço), com juros, multa e desconto. |
| Segurança | Login, usuários, permissões por tela e por ação, perfis prontos, histórico de alterações, troca de senha. |
| Painel | Tela inicial com contas vencidas e a vencer, faturamento do mês, OS em andamento e pendências. |

### Fora do escopo (nesta versão)

- Transmissão de NF-e/NFS-e à SEFAZ ou à prefeitura (as notas são registros internos; não há assinatura digital).
- Importação do XML da NF-e do fornecedor (as tabelas `nfes`/`prod_nfes` estão reservadas para isso).
- Pagamento parcial de contas: cada parcela é paga de uma vez.
- Recuperação de senha por e-mail (a senha é redefinida pelo administrador).
- Várias empresas/filiais no mesmo banco.
- Aplicativo móvel; o sistema é web e funciona no navegador do computador da loja.

## 1.3 Definições, siglas e abreviações

| Termo | Significado |
|---|---|
| **OS** | Ordem de serviço: registro do aparelho recebido para conserto, do atendimento até a entrega. |
| **Abertura da OS** | Parte feita no balcão: cliente, aparelho, defeito relatado, acessórios, atendente. |
| **Parte técnica** | Parte feita na bancada: serviços executados, peças, procedimentos, dados do equipamento, situação. |
| **Situação da OS** | Cadastro livre (ABERTA, AGUARDANDO PEÇA, FECHADA...). O **nome** define se a OS está fechada ou cancelada (ver RN da OS). |
| **Nota de entrada** | Nota fiscal de compra de mercadoria. Confirmada, soma o estoque e gera contas a pagar. |
| **Nota de saída** | Nota de venda de produtos. Confirmada, baixa o estoque e gera contas a receber. |
| **Nota de serviço** | Nota dos serviços prestados (mesma tabela da nota de saída, tipo SERVICO). Não mexe no estoque. |
| **Confirmar (conferir)** | Efetivar a nota: situação PENDENTE → CONFERIDA, com os efeitos de estoque e financeiro. |
| **Custo médio** | Custo médio ponderado do produto: (saldo × custo atual + quantidade × custo da entrada) ÷ novo saldo. |
| **Rateio** | Distribuição do frete, seguro e outras despesas da nota entre os itens, proporcional ao valor de cada um. |
| **Condição de pagamento** | Regra de parcelamento: parcelas com percentual, dias após a emissão e forma de pagamento. |
| **Conta avulsa** | Conta a pagar sem nota de entrada (aluguel, manutenção, serviços contratados). |
| **Módulo** | Uma tela do sistema, unidade das permissões (CLIENTES, NOTAS_ENTRADA...). |
| **Perfil** | Modelo pronto de permissões (Atendente, Técnico, Financeiro...) usado para preencher a matriz de um usuário. |
| **RF / RNF / RN / UC** | Requisito funcional / não funcional / regra de negócio / caso de uso. |

## 1.4 A empresa

A **Kaneko** é uma assistência técnica de informática em Foz do Iguaçu (PR). Atende pessoas e pequenas empresas:
recebe notebooks, desktops, monitores e impressoras para diagnóstico e conserto, vende peças e acessórios e compra
essas peças de distribuidores da região.

A equipe é pequena: o dono (que também administra o financeiro), atendentes no balcão e técnicos na bancada. Antes do
KERP o controle era feito em planilhas e em um sistema antigo, sem ligação entre OS, estoque e financeiro.

## 1.5 Visão geral do documento

O capítulo 02 descreve o negócio; 03 e 07 o modelo de dados; 04 e 05 os requisitos e casos de uso; 06 as telas;
08, 09 e 11 os diagramas; 10 os requisitos não funcionais. O README da raiz do repositório explica como instalar,
rodar e testar o sistema.
