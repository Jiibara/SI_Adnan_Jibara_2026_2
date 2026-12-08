# 0002 — Procedimentos sugeridos ligados ao defeito, não ao tipo de defeito

**Situação:** aceita (decisão do dono da empresa).

## Contexto

Ao abrir a OS, o atendente informa os defeitos relatados. A bancada quer que o checklist já venha com os
procedimentos que cada defeito costuma exigir.

## Decisão

Os procedimentos são ligados a cada **defeito** (tabela `defeitos_procedimentos`), no cadastro de Defeitos
("Procedimentos sugeridos"). Na abertura da OS, os procedimentos ativos dos defeitos informados entram no
checklist, uma vez cada, desmarcados, na mesma transação que grava a OS.

## Alternativas descartadas

- **Ligar ao tipo de defeito:** menos cadastro, mas defeitos do mesmo tipo pedem procedimentos diferentes
  (ex.: dois defeitos de energia com testes distintos).

## Consequências

- A sugestão acontece só na abertura; os defeitos da OS não mudam depois.
- Sem o script `defeitos-procedimentos.sql` aplicado, o sistema funciona como antes (a seção some do cadastro).
