# 0003 — Divisão em parcelas: cada uma para baixo, a última fecha o total

**Situação:** aceita.

## Contexto

Dividir um valor pela condição de pagamento quase nunca dá centavos exatos (R$ 50,00 em três vezes). A soma das
parcelas tem de bater com o total da nota ou da conta, e o que a tela mostra em "Gerar parcelas" tem de ser o
que fica gravado.

## Decisão

- Todo valor em dinheiro é arredondado com **arredondamento comercial** (`MidpointRounding.AwayFromZero`:
  0,005 → 0,01), nunca com o padrão do .NET (que arredonda meio centavo para o par).
- Ao dividir, cada parcela é calculada pelo percentual e arredondada **para baixo**; a **última fecha o total**.
  Ex.: R$ 50,00 em 33,33% / 33,33% / 33,34% = 16,66 + 16,66 + 16,68.
- A divisão é feita sempre por `Backend/Utils/Parcelamento.Dividir`, tanto na geração das contas quanto nas prévias das
  telas.

## Alternativas descartadas

- **Arredondar cada parcela normalmente:** a soma pode passar ou faltar um centavo.
- **Distribuir os centavos que sobram entre as parcelas:** valores mais parecidos, mas a regra fica mais difícil
  de explicar ao cliente; a diferença vai toda na última parcela.

## Consequências

- A última parcela pode ser alguns centavos maior que as outras.
- Qualquer tela ou rotina nova que divida valores deve usar `Parcelamento.Dividir`.
