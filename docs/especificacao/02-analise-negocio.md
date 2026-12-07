# 02 — Análise de Negócio

## 2.1 Contexto

A assistência técnica tem três frentes que se alimentam:

1. **Atendimento e conserto** — o cliente traz o aparelho, o atendente registra o problema, o técnico diagnostica,
   pede aprovação de peças, executa o serviço e o aparelho é entregue.
2. **Compra e venda de peças** — a loja compra peças de distribuidores, usa nos consertos e também vende no balcão.
3. **Financeiro** — pagar fornecedores e despesas, receber dos clientes, acompanhar o que vence.

## 2.2 Processos atuais (antes do sistema)

| Processo | Como era feito | Problema |
|---|---|---|
| Abertura da OS | Ficha de papel ou planilha. | Ficha perdida; sem histórico do cliente; sem saber quem atendeu. |
| Bancada | Anotações do técnico na ficha. | Serviços e peças não chegavam corretos à cobrança. |
| Estoque | Contagem manual. | Peça usada na OS e não baixada; custo da peça desconhecido. |
| Compras | Notas guardadas em pasta; boletos anotados. | Boleto vencido sem perceber; sem custo médio. |
| Cobrança | Valor calculado na hora pelo atendente. | Esquecer serviços; parcelamento sem controle. |
| Acesso | Todos usavam o mesmo login no sistema antigo. | Sem saber quem alterou; atendente vendo o financeiro. |

## 2.3 Processos com o KERP

```mermaid
flowchart LR
    A[Cliente traz o aparelho] --> B[Abertura da OS<br/>atendente]
    B --> C[Parte técnica<br/>técnico]
    C -->|peça necessária| D[Pedido de compra]
    D --> E[Nota de entrada<br/>confirmar]
    E -->|estoque + contas a pagar| C
    C --> F[OS fechada]
    F --> G[Nota de serviço<br/>e nota de saída]
    G -->|contas a receber<br/>baixa de estoque| H[Recebimento]
    E --> I[Pagamento ao fornecedor]
```

## 2.4 Regras gerais do negócio

| # | Regra |
|---|---|
| RG01 | O estoque só muda por documento: nota de entrada confirmada soma; nota de saída confirmada baixa; cancelar desfaz. Não há ajuste manual de saldo. |
| RG02 | O custo do produto é o custo médio ponderado das entradas (com frete, seguro e despesas rateados). A saída usa o custo médio vigente. |
| RG03 | Não se vende o que não há em estoque: a nota de saída não é confirmada sem saldo suficiente. |
| RG04 | Toda nota confirmada gera as parcelas conforme a condição de pagamento: percentual e dias após a emissão; a última parcela absorve o arredondamento. |
| RG05 | Nota confirmada não é editada; para corrigir, cancela-se (com motivo) e lança-se de novo. |
| RG06 | Não se cancela nota com parcela já paga/recebida, nem nota cujo produto já teve movimento posterior (seria preciso nota de devolução). |
| RG07 | Uma OS fechada não é mais alterada. Só OS fechada e não cancelada gera nota, no máximo uma nota de saída e uma de serviço ativas. |
| RG08 | A situação da OS é cadastrável; o **nome** define o efeito: contendo "fechad", "entreg", "finaliz" ou "conclu" fecha a OS; contendo "cancel" cancela (decisão do dono da empresa). |
| RG09 | Peças da OS só entram na nota de saída se aprovadas pelo cliente. |
| RG10 | Cada usuário acessa só as telas e ações liberadas para ele; ninguém pode desativar a si mesmo, e sempre resta ao menos um usuário capaz de gerenciar usuários. |
| RG11 | Toda alteração registra quem a fez e quando (auditoria em todas as tabelas); alterações de usuários e permissões ficam em histórico que não pode ser apagado. |

## 2.5 Partes interessadas e usuários

| Ator | Papel | O que usa |
|---|---|---|
| Administrador (dono) | Configura o sistema, usuários e permissões; acompanha o financeiro. | Tudo. |
| Atendente | Recebe o cliente, abre a OS, cadastra clientes, consulta OS. | Clientes, abertura de OS, consultas. |
| Técnico | Diagnostica e executa o serviço. | Parte técnica da OS, defeitos, procedimentos. |
| Financeiro | Compras, notas e contas. | Compras, notas fiscais, contas a pagar e a receber. |
| Sistema (gatilho do banco) | Registra auditoria. | Todas as tabelas. |

## 2.6 Necessidades atendidas

- Histórico completo do cliente e do aparelho.
- Ligação direta OS → nota → contas a receber, sem redigitar valores.
- Estoque e custo médio confiáveis, sem ajuste manual.
- Visão do que vence (painel inicial) e do que está pendente.
- Controle de acesso por pessoa e registro de quem fez cada alteração.
