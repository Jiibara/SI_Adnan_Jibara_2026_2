# 0001 — OS fechada ou cancelada definida pelo nome da situação

**Situação:** aceita (decisão do dono da empresa; ver RG08 em `especificacao/02-analise-negocio.md`).

## Contexto

As situações da OS são cadastradas pela empresa (ABERTA, AGUARDANDO PEÇA, FECHADA, ENTREGUE...) e mudam com o
tempo. O sistema precisa saber quais delas encerram a OS (bloqueiam alterações, liberam o faturamento) e quais
cancelam. A tabela `situacoes_os` não tem coluna para isso.

## Decisão

O efeito vem do **nome** da situação:

- contém "fechad", "entreg", "finaliz" ou "conclu" → OS fechada;
- contém "cancel" → OS cancelada (fechada e não faturável).

A regra fica num lugar só, `OrdemServicoRepository.SituacaoFechada` / `SituacaoFaturavel`, e a mesma lista vira a
expressão regular usada nas consultas (lista de abertas, filtro de período).

## Alternativas descartadas

- **Coluna "tipo" em `situacoes_os` (aberta/fechada/cancelada):** mais explícita, mas obriga o dono a classificar
  cada situação e muda o banco; ele preferiu que o nome bastasse.
- **Situações fixas no código:** a empresa perderia a liberdade de criar as suas.

## Consequências

- Renomear uma situação pode mudar o efeito dela (ex.: "AGUARDANDO ENTREGA" fecha a OS, porque contém "entreg").
  O cadastro de situações deve ser feito sabendo disso.
- Uma OS fechada não pode mais ser alterada; a checagem é feita com a OS travada ([0005](0005-regras-de-situacao-dentro-da-transacao.md)).
