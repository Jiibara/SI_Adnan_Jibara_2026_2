# 0005 — Regras de situação conferidas dentro da transação, com a linha travada

**Situação:** aceita.

## Contexto

Várias regras dependem da situação atual do registro: só nota PENDENTE é editada, OS fechada não muda, parcela
paga não é paga de novo. Se a tela lesse a situação e só depois gravasse, dois usuários ao mesmo tempo poderiam
passar pela checagem (ex.: confirmar e cancelar a mesma nota, pagar duas vezes a mesma parcela).

## Decisão

A checagem acontece **dentro** da mesma `Banco.TransacaoAsync` que grava, depois de travar a linha com
`SELECT ... FOR UPDATE` (`TravarSituacaoAsync` nos repositórios de notas e de OS, `TravarAsync` nas contas
avulsas). Quem chega depois espera o primeiro terminar e já lê a situação nova. A regra violada vira
`InvalidOperationException` com a mensagem do caso de uso, que a tela mostra.

## Alternativas descartadas

- **Ler antes e gravar depois (fora da transação):** simples, mas tem a janela de concorrência acima.
- **Controle de versão otimista (coluna `versao`):** resolveria, mas muda todas as tabelas e as telas; a trava
  por linha basta para o volume da empresa.

## Consequências

- Toda regra nova do tipo "só se a situação for X" segue este padrão.
- Operações de várias etapas (confirmar nota: estoque + contas + situação) ficam todas na mesma transação: ou
  tudo é gravado, ou nada.
