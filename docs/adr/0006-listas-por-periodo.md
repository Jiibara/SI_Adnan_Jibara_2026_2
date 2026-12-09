# 0006 — Listas que crescem sempre abrem por período, sem paginação

**Situação:** aceita (2026-12-08). A pesquisa na tela foi substituída pela paginação no banco em
[0009](0009-paginacao-no-servidor.md); o período continua valendo.

## Contexto

As telas de lista carregavam a tabela inteira e filtravam na tela. Notas, contas e OS só crescem: em alguns anos
essas telas ficariam lentas e pesadas para o servidor.

## Decisão

- As listas de notas (entrada, saída, serviço), contas (a pagar, a receber, avulsas) e OS abrem com os
  **últimos 90 dias** (seletor: 30 dias, 90 dias, 12 meses, todo o período).
- O corte é feito **no banco**: pela data de emissão (notas), de vencimento (contas) ou de atendimento (OS).
- O que está **em aberto** aparece sempre, qualquer que seja a data: nota ou conta PENDENTE (e conta avulsa
  PARCIAL), OS não fechada.
- A pesquisa por texto continua na tela, dentro do período carregado.

## Alternativas descartadas

- **Paginação com pesquisa no banco:** resolve qualquer volume, mas exige reescrever a pesquisa "por qualquer
  coluna" em SQL e mudar o componente de lista. Fica para quando o volume justificar.
- **Não fazer nada:** hoje é rápido, mas o problema cresce sem aviso.

## Consequências

- Para achar um registro antigo e já encerrado, o usuário amplia o período.
- Os cadastros (clientes, produtos...) continuam carregando tudo; crescem devagar.
