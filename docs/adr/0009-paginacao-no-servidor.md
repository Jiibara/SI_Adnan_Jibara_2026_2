# 0009 — Listas que crescem sempre paginadas no banco

**Situação:** aceita (2026-12-09). Completa a [0006](0006-listas-por-periodo.md): o período continua; a pesquisa
deixa de ser feita na tela.

## Contexto

Com a 0006, as listas de notas, contas e OS passaram a abrir só com os últimos 90 dias, mas ainda traziam para a
memória do servidor tudo o que estava no período, e a pesquisa era feita ali. Com "Todo o período", depois de anos
de uso, a tela traria dezenas de milhares de linhas, e cada tela aberta guardaria a sua cópia.

## Decisão

- As seis listas (notas de entrada, saída e serviço; contas a pagar, a receber e avulsas; OS) pedem ao banco
  **uma página de 50 linhas** e o total de registros (`Backend/Data/ListagemPaginada`: uma contagem e uma consulta com
  `LIMIT`/`OFFSET`).
- A **pesquisa** vai para o banco: um texto só, procurado (`ILIKE`, sem diferenciar maiúsculas) nas mesmas
  colunas que a tela pesquisava (número, série, modelo, fornecedor/cliente, situação exibida, datas...). Os
  filtros das contas avulsas (fornecedor, situação, faixa de vencimento) também.
- A tela espera o usuário parar de digitar (350 ms) antes de consultar, e só mostra a resposta da última consulta.
- Os totais em valor do rodapé ("Em aberto") são somados no banco sobre tudo o que atende à pesquisa e ao
  período, não só sobre a página.
- O período da 0006 continua igual (corte no banco; o que está em aberto aparece sempre).
- As notas de entrada passam a vir das mais recentes para as mais antigas; as outras listas mantêm a ordem.

## Alternativas descartadas

- **Rolagem infinita / virtualização:** some com o total e com "ir para a página X"; para conferência de contas,
  páginas numeradas são mais fáceis de seguir.
- **Busca total na memória com cache:** continua pesando com o volume, que é o problema a resolver.

## Consequências

- Regra que dependia da lista inteira na memória passou para o banco: a conta avulsa repetida é recusada pela
  chave primária, e o cancelamento confere as parcelas pagas no repositório (já conferia).
- A pesquisa procura o texto inteiro digitado num campo combinado; "nome PAGA" não combina duas colunas.
- Os cadastros (clientes, produtos...) continuam carregando tudo; crescem devagar.
