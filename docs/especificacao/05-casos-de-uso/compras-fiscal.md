# 05.3 — Compras e Fiscal (UC2xx)

## UC201 — Registrar pedido de compra

**Ator:** financeiro (módulo Compras).

**Fluxo principal:** o usuário informa fornecedor, data, previsão de entrega, condição de pagamento, observações e
os itens (produto, quantidade, valor). A situação começa ABERTA e pode ir para PENDENTE, PARCIAL, RECEBIDA ou
CANCELADA. Pedidos ABERTA, PENDENTE ou PARCIAL podem ser importados na nota de entrada (UC202).

| RN | Regra |
|---|---|
| RN101 | A previsão de entrega não pode ser anterior à data da compra. |

| # | Mensagem |
|---|---|
| E1 | "A previsão de entrega não pode ser anterior à data da compra." |

---

## UC202 — Lançar nota de entrada

**Ator:** financeiro (módulo Notas de Entrada, "Incluir" ou "Editar").

### Fluxo principal

A lista de notas abre com as emitidas nos últimos 90 dias (seletor: 30 dias, 90 dias, 12 meses ou todo o
período); notas PENDENTE aparecem sempre. As mais recentes vêm primeiro, 50 por página, e a pesquisa procura no
banco todas as notas do período. O mesmo vale para as notas de saída e de serviço.

1. O usuário clica em "+ Nova Nota" e informa modelo, série, número e fornecedor (a chave da nota).
2. Opcionalmente, no campo Pedido de compra, clica em "Pesquisar" e escolhe um pedido do fornecedor: os itens são importados.
3. Informa datas de emissão e chegada, frete (CIF/FOB), transportadora, valores de frete, seguro, outras
   despesas e desconto.
4. Adiciona os itens: produto (pesquisa), quantidade, valor unitário e desconto.
5. O sistema **rateia** frete, seguro e outras despesas entre os itens, proporcionalmente ao valor de cada um, e
   calcula o **custo final** de cada item: (valor do item + rateios − desconto) ÷ quantidade.
6. O usuário escolhe a condição de pagamento e clica em "Gerar parcelas" para conferir a previsão das parcelas.
7. O usuário salva com a situação PENDENTE (rascunho) ou CONFERIDA (segue para o UC203).

### Regras de negócio

| RN | Regra |
|---|---|
| RN201 | A chave (modelo, série, número, fornecedor) é obrigatória antes de itens e parcelas e não pode se repetir. |
| RN202 | Cada produto aparece uma vez por nota; quantidade e valor unitário maiores que zero. |
| RN203 | O desconto unitário não pode ser maior que o valor unitário. |
| RN204 | Nota salva sempre fica PENDENTE; só o UC203 a torna CONFERIDA. |
| RN205 | Só nota PENDENTE pode ser editada ou excluída. |
| RN206 | O pedido importado deve ser do mesmo fornecedor da nota. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "Informe Modelo, Série, Número e Fornecedor antes de continuar." |
| E2 | "Já existe uma nota com esse número, modelo, série e fornecedor, ou há produto repetido." |
| E3 | "Este produto já foi adicionado à nota." |
| E4 | "O desconto unitário não pode ser maior que o valor unitário do produto." |
| E5 | "A nota está com situação [situação] e não pode mais ser editada." |
| E6 | "O pedido selecionado pertence a outro fornecedor. Selecione um pedido do fornecedor atual." |

---

## UC203 — Confirmar nota de entrada

**Ator:** financeiro ("Editar" em Notas de Entrada).

**Pré-condição:** nota PENDENTE, com itens e condição de pagamento.

### Fluxo principal

Tudo numa única transação; se qualquer passo falhar, nada é gravado.

1. O sistema trava a nota e confere que está PENDENTE.
2. Para cada item, registra a **entrada no estoque**: novo saldo = saldo + quantidade; novo custo médio =
   (saldo × custo médio + quantidade × custo final) ÷ novo saldo (ou o próprio custo final, se o saldo era zero).
   O movimento guarda saldo e custo médio antes e depois.
3. Gera as **contas a pagar**: uma parcela por parcela da condição, valor = total × percentual **arredondado para
   baixo** no centavo; a **última parcela fecha o total** (fica com a sobra); vencimento = emissão + dias;
   situação PENDENTE.
4. Muda a nota para CONFERIDA (data de chegada = hoje, se vazia).

**Exemplo:** nota de R$ 50,00 na condição 33,33% / 33,33% / 33,34% em 30/60/90 dias gera R$ 16,66 + R$ 16,66 +
R$ 16,68 (a parcela de 34% fica com o maior valor). A prévia "Gerar parcelas" da tela usa a mesma regra.

### Regras de negócio

| RN | Regra |
|---|---|
| RN301 | Só nota PENDENTE pode ser confirmada. |
| RN302 | A nota precisa de pelo menos um produto, condição de pagamento e valor total maior que zero. |
| RN303 | A condição precisa ter parcelas somando 100%. |
| RN304 | Não pode haver contas já geradas para a nota. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "A nota não pode ser confirmada porque está com situação [situação]." |
| E2 | "A nota não pode ser confirmada porque não possui produtos." |
| E3 | "A nota de entrada não possui uma condição de pagamento." |
| E4 | "O valor total da nota deve ser maior que zero." |
| E5 | "A condição de pagamento não possui parcelas configuradas." |
| E6 | "Os percentuais das parcelas devem totalizar 100%. Total atual: [x]%." |
| E7 | "Já existem contas a pagar geradas para esta nota." |

---

## UC204 — Cancelar nota de entrada

**Ator:** financeiro ("Cancelar" em Notas de Entrada).

### Fluxo principal

1. O usuário clica em "Cancelar" na nota e informa o motivo.
2. Se a nota estava CONFERIDA, o sistema, na mesma transação: cancela as contas a pagar pendentes e **desfaz o
   estoque**, voltando saldo e custo médio aos valores gravados antes da entrada.
3. A nota fica CANCELADA, com o motivo.

### Regras de negócio

| RN | Regra |
|---|---|
| RN401 | O motivo é obrigatório (até 150 caracteres). |
| RN402 | Não se cancela nota com parcela já paga. |
| RN403 | Não se desfaz o estoque se o produto teve qualquer movimento depois (ou na mesma data) da entrada: seria preciso uma nota de devolução. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "O motivo do cancelamento é obrigatório." |
| E2 | "O motivo do cancelamento deve ter no máximo 150 caracteres." |
| E3 | "A nota de entrada já está cancelada." |
| E4 | "Há contas a pagar já baixadas para esta nota. Estorne os pagamentos antes de cancelar." |
| E5 | "Não é possível desfazer o estoque do produto [id]: há movimentações posteriores ou com a mesma data. Utilize uma nota de devolução." |

---

## UC205 — Emitir nota de saída de produtos

**Ator:** financeiro (módulo Notas de Saída).

### Fluxo principal

1. "+ Nova Nota"; o modelo e a série vêm preenchidos (55/1). Opcionalmente o usuário escolhe uma OS no campo OS (UC104).
2. O usuário escolhe cliente, condição de pagamento, frete e transportadora, e os produtos (quantidade, valor,
   desconto).
3. Ao salvar, o sistema **gera o número** (maior número do modelo/série + 1, com trava para não repetir).
4. Salvando com situação CONFERIDA, o sistema confirma na mesma operação:
   - baixa o estoque de cada produto ao **custo médio atual** (o custo médio não muda na saída);
   - gera as contas a receber pela condição de pagamento (mesma regra de parcelas do UC203);
   - muda a nota para CONFERIDA.

### Regras de negócio

| RN | Regra |
|---|---|
| RN501 | A nota precisa de ao menos um produto. |
| RN502 | **Não há estoque negativo:** a confirmação falha se algum produto não tiver saldo suficiente, e nada é baixado. |
| RN503 | Só nota PENDENTE pode ser editada ou confirmada. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "Adicione ao menos um produto." |
| E2 | "Saldo insuficiente do produto [id]: disponível [saldo], solicitado [quantidade]." |
| E3 | "A nota não pode ser confirmada porque está com situação [situação]." |

---

## UC206 — Cancelar nota de saída ou de serviço

**Fluxo principal:** igual ao UC204: motivo obrigatório; se a nota estava CONFERIDA, cancela as contas a receber
(bloqueado se alguma já foi recebida) e, para nota de produtos, devolve o estoque. A OS de origem volta a poder ser
faturada.

| # | Mensagem |
|---|---|
| E1 | "O motivo do cancelamento é obrigatório." |
| E2 | "A nota de saída já está cancelada." |
| E3 | "Há contas a receber já baixadas para esta nota. Estorne os recebimentos antes de cancelar." |

---

## UC207 — Emitir nota de serviço

**Ator:** financeiro (módulo Notas de Serviço).

**Fluxo principal:** igual ao UC205, mas os itens são **serviços**; modelo e série padrão SE/1; a confirmação gera
contas a receber e **não** mexe no estoque. Normalmente é gerada a partir de uma OS fechada (UC104).

| # | Mensagem |
|---|---|
| E1 | "Adicione ao menos um serviço." |
| E2 | "A nota não pode ser confirmada porque não possui serviços." |
