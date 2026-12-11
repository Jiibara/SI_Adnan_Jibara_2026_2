# Decisões de arquitetura (ADR)

Cada arquivo registra uma decisão que não é óbvia lendo o código: o que foi decidido, por quê e o que foi
descartado. Uma decisão nova ganha o próximo número; uma decisão revista ganha um ADR novo que cita o antigo.

| # | Decisão |
|---|---|
| [0001](0001-os-fechada-pelo-nome-da-situacao.md) | OS fechada ou cancelada definida pelo nome da situação |
| [0002](0002-procedimentos-sugeridos-por-defeito.md) | Procedimentos sugeridos ligados ao defeito, não ao tipo de defeito |
| [0003](0003-divisao-em-parcelas.md) | Divisão em parcelas: cada uma para baixo, a última fecha o total |
| [0004](0004-estoque-so-pelos-movimentos.md) | Saldo e custo médio alterados só pelos movimentos de estoque |
| [0005](0005-regras-de-situacao-dentro-da-transacao.md) | Regras de situação conferidas dentro da transação, com a linha travada |
| [0006](0006-listas-por-periodo.md) | Listas que crescem sempre abrem por período, sem paginação |
| [0007](0007-pastas-por-modulo.md) | Arquivos organizados por módulo, com os namespaces de antes |
| [0008](0008-migracoes-com-dbup.md) | Banco criado e atualizado por migrações numeradas (DbUp), aplicadas como postgres |
| [0009](0009-paginacao-no-servidor.md) | Listas que crescem sempre paginadas no banco, com a pesquisa no banco |
| [0010](0010-divisao-frontend-backend.md) | Código dividido em pastas Backend/ e Frontend/, com os módulos dentro de cada uma |
