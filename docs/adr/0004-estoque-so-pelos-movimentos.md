# 0004 — Saldo e custo médio alterados só pelos movimentos de estoque

**Situação:** aceita.

## Contexto

`produtos.saldo` e `produtos.custo_medio` mudam com as notas de entrada e de saída. O cadastro de produtos também
grava a linha do produto, e um formulário aberto há tempo poderia regravar um saldo antigo por cima do atual.

## Decisão

- Só `MovimentoEstoqueRepository` altera saldo e custo médio, sempre registrando um movimento
  (`movimentos_estoque_entrada` / `movimentos_estoque_saida`) com os valores antes e depois.
- O cadastro de produtos (`ProdutosRepository`) nunca grava essas colunas.
- Confirmar uma nota registra o movimento; cancelar a nota o desfaz, na mesma transação.
- A saída não deixa o saldo negativo.

## Consequências

- Todo saldo tem rastro: dá para explicar qualquer valor pela lista de movimentos (view `movimento_estoque`).
- Não existe ajuste manual de estoque; uma correção precisa de uma nota (ou de uma rotina nova que registre
  movimento).
