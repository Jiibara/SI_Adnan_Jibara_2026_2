# 05.4 — Financeiro (UC3xx)

As contas a pagar de nota e as contas a receber **não são digitadas**: nascem da confirmação das notas (UC203,
UC205, UC207) e são canceladas pelo cancelamento delas. Só as contas avulsas são lançadas à mão.

## UC301 — Pagar parcela de nota de entrada

**Ator:** financeiro ("Editar" em Contas a Pagar).

### Fluxo principal

1. O usuário abre Contas a Pagar; o sistema lista as parcelas com nota, fornecedor, parcela (n/total), valor,
   vencimento e situação (PENDENTE, PAGA ou CANCELADA). A lista abre com os vencimentos dos últimos 90 dias em
   diante (seletor: 30 dias, 90 dias, 12 meses ou todo o período); parcelas pendentes aparecem sempre. A lista
   mostra 50 parcelas por página; a pesquisa (e, nas avulsas, os filtros de fornecedor, situação e vencimento)
   procura no banco, e o "Em aberto" do rodapé soma tudo o que atende ao filtro, não só a página. O mesmo vale
   para Contas a Receber e Contas a Pagar Avulsas.
2. Clica em "Pagar" numa parcela pendente.
3. Confere a data do pagamento (hoje) e a forma de pagamento. O sistema calcula, com os percentuais da condição
   de pagamento da nota (copiados para a parcela quando ela foi gerada):
   - pago **até o vencimento**: desconto = valor × % desconto;
   - pago **depois do vencimento**: multa = valor × % multa, e juros = valor × % juros × dias de atraso ÷ 30.

   A tela mostra desconto, juros, multa, os dias de atraso e o **valor a pagar** = original − desconto + juros +
   multa. Os valores não são digitados: a mesma conta é refeita ao gravar.
4. Confirma; a parcela fica PAGA com valor, data e forma.

### Regras de negócio

| RN | Regra |
|---|---|
| RN101 | Só parcela PENDENTE pode ser paga; a checagem é feita com a parcela travada. |
| RN102 | Data do pagamento obrigatória; desconto, juros e multa calculados pelo sistema (mesma regra da conta avulsa, UC304); valor final maior que zero. |
| RN103 | Parcela paga impede o cancelamento da nota de origem (UC204). |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "A data do pagamento é obrigatória." |
| E2 | "A conta a pagar não pode ser paga porque está com situação [situação]." |
| E3 | "O valor final do pagamento deve ser maior que zero." |

---

## UC302 — Receber parcela

**Ator:** financeiro ("Editar" em Contas a Receber).

**Fluxo principal:** igual ao UC301, na tela Contas a Receber, com o botão "Receber": desconto, juros e multa
são calculados da mesma forma, com os percentuais da condição da nota de saída ou de serviço. A parcela fica
RECEBIDO.

| # | Mensagem |
|---|---|
| E1 | "A data do recebimento é obrigatória." |
| E2 | "O valor final do recebimento deve ser maior que zero." |

---

## UC303 — Lançar conta a pagar avulsa

**Ator:** financeiro ("Incluir" em Contas a Pagar Avulsas).

**Objetivo:** registrar despesas sem nota de entrada (aluguel, manutenção, serviços contratados).

### Fluxo principal

1. "+ Nova Conta": o usuário informa fornecedor, número/modelo/série do documento, data de emissão, valor e
   condição de pagamento.
2. Clica em "Gerar parcelas": o sistema divide o valor pela condição (percentuais e dias), com juros, multa e
   desconto da condição.
3. O usuário pode ajustar valores e vencimentos das parcelas e salva. Todas nascem PENDENTE, sem pagamento.

| RN | Regra |
|---|---|
| RN301 | Fornecedor, número, modelo, série, emissão, vencimento, condição de pagamento e forma de pagamento de cada parcela obrigatórios; valores maiores que zero; percentuais não negativos. |
| RN302 | A soma das parcelas deve ser igual ao valor original. |
| RN303 | Não pode haver parcelas com o mesmo número. |
| RN304 | A conta é criada sem pagamento; o pagamento é sempre pelo UC304. |

| # | Mensagem |
|---|---|
| E1 | "Informe ao menos uma parcela." |
| E2 | "Há parcelas com o mesmo número." |
| E3 | "Informe o fornecedor." / "Informe o número da nota." / "Informe a data de vencimento." |
| E4 | "O valor da parcela deve ser maior que zero." |
| E5 | "Selecione a condição de pagamento." / "Selecione a forma de pagamento de todas as parcelas." |

---

## UC304 — Pagar conta avulsa

**Ator:** financeiro ("Editar" em Contas a Pagar Avulsas).

### Fluxo principal

1. O usuário clica em "Pagar" na parcela e informa data e forma de pagamento.
2. O sistema calcula automaticamente, pelas regras da condição:
   - pago **até o vencimento**: desconto = valor × % desconto;
   - pago **depois do vencimento**: multa = valor × % multa, e juros = valor × % juros × dias de atraso ÷ 30
     (valores arredondados a 2 casas, ,5 para cima).
3. Mostra o valor a pagar (original − desconto + juros + multa) e o usuário confirma.

| RN | Regra |
|---|---|
| RN401 | Forma de pagamento obrigatória; data não pode ser futura nem anterior à emissão. |
| RN402 | Só parcela não paga e não cancelada pode ser paga. |

| # | Mensagem |
|---|---|
| E1 | "Informe a forma de pagamento." |
| E2 | "A data de pagamento não pode ser futura." |
| E3 | "A data de pagamento não pode ser anterior à data de emissão." |
| E4 | "Esta parcela já foi paga." |
| E5 | "Uma parcela cancelada não pode ser paga." |

---

## UC305 — Cancelar conta avulsa

**Ator:** financeiro ("Cancelar" em Contas a Pagar Avulsas).

**Fluxo principal:** o usuário clica em "Cancelar" numa parcela; o sistema mostra todas as parcelas daquela conta e,
confirmado, cancela a conta inteira.

| # | Mensagem |
|---|---|
| E1 | "Não é possível cancelar: existe parcela paga nesta conta." |
| E2 | "Esta conta já está cancelada." |

---

## UC306 — Consultar o painel

**Ator:** qualquer usuário (a tela inicial não tem permissão própria).

**Fluxo principal:** ao entrar, o sistema mostra, **apenas para os módulos que o usuário pode pesquisar**:

| Bloco | Conteúdo | Módulo exigido |
|---|---|---|
| Contas a pagar | Vencidas e a vencer nos próximos 7 dias (valor e quantidade), somando notas e avulsas. | Contas a Pagar e/ou Avulsas |
| Contas a receber | Vencidas e a vencer em 7 dias. | Contas a Receber |
| Faturamento do mês | Notas de saída e de serviço confirmadas no mês, com o valor do mês anterior. | Notas de Saída e/ou de Serviço |
| OS em andamento | Quantidade por situação e as abertas há mais tempo. | Ordens de Serviço |
| OS a faturar | OS fechadas ainda sem nota. | Ordens de Serviço |
| Notas pendentes | Notas de entrada, saída e serviço ainda não confirmadas. | Notas correspondentes |
| Lista de contas | Contas vencidas e dos próximos 7 dias, por vencimento. | Contas |

Usuário sem nenhum desses módulos vê só a saudação. Cada card leva à tela de origem.
