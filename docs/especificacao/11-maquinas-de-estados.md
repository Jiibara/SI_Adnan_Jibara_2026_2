# 11 — Máquinas de Estados

## 11.1 Nota de entrada e nota de saída

As notas de entrada, de saída e de serviço têm o mesmo ciclo.

```mermaid
stateDiagram-v2
    [*] --> PENDENTE: lançar (UC202 / UC205 / UC207)
    PENDENTE --> PENDENTE: editar itens e valores
    PENDENTE --> [*]: excluir
    PENDENTE --> CONFERIDA: confirmar<br/>(estoque + contas geradas)
    PENDENTE --> CANCELADA: cancelar com motivo
    CONFERIDA --> CANCELADA: cancelar com motivo<br/>(desfaz estoque e contas)<br/>só sem parcela paga e sem movimento posterior
    CANCELADA --> [*]
```

| Estado | Edita | Confirma | Cancela | Efeito no estoque | Contas |
|---|---|---|---|---|---|
| PENDENTE | sim | sim | sim | nenhum | nenhuma |
| CONFERIDA | não | não | sim (com restrições) | entrada soma / saída baixa | geradas |
| CANCELADA | não | não | não | desfeito | canceladas |

## 11.2 Contas a pagar e a receber

```mermaid
stateDiagram-v2
    [*] --> PENDENTE: nota confirmada (ou conta avulsa lançada)
    PENDENTE --> PAGA: pagar / receber (UC301, UC302, UC304)
    PENDENTE --> CANCELADA: nota cancelada (ou conta avulsa cancelada)
    PAGA --> [*]
    CANCELADA --> [*]
```

- Na conta a receber o estado final de baixa chama-se RECEBIDO.
- A conta avulsa é exibida como VENCIDA quando está pendente e passou do vencimento (estado calculado pela tela).
- Uma parcela PAGA bloqueia o cancelamento da nota de origem e da conta avulsa.

## 11.3 Ordem de serviço

As situações são cadastráveis; o comportamento vem do nome (RN301 do [UC103](05-casos-de-uso/ordem-servico.md#uc103--fechar-ou-cancelar-a-os)).

```mermaid
stateDiagram-v2
    [*] --> Aberta: abrir OS (UC101)
    Aberta --> Aberta: parte técnica (UC102)<br/>ex.: EM ANDAMENTO, AGUARDANDO PEÇA
    Aberta --> Fechada: situação com fechad/entreg/finaliz/conclu
    Aberta --> Cancelada: situação com cancel
    Fechada --> Faturada: nota de serviço e/ou de saída (UC104)
    Faturada --> Fechada: nota cancelada
    Fechada --> [*]
    Cancelada --> [*]
```

| Estado | Edita | Gera nota |
|---|---|---|
| Aberta (qualquer outra situação) | sim | não |
| Fechada | não | sim, uma de cada tipo |
| Cancelada | não | não |

## 11.4 Pedido de compra

```mermaid
stateDiagram-v2
    [*] --> ABERTA
    ABERTA --> PENDENTE
    ABERTA --> PARCIAL
    PENDENTE --> PARCIAL
    PARCIAL --> RECEBIDA
    ABERTA --> RECEBIDA
    PENDENTE --> RECEBIDA
    ABERTA --> CANCELADA
    PENDENTE --> CANCELADA
    RECEBIDA --> [*]
    CANCELADA --> [*]
```

Pedidos ABERTA, PENDENTE ou PARCIAL podem ser importados numa nota de entrada. A situação do pedido é mantida pelo
usuário na tela de Compras.

## 11.5 Usuário

```mermaid
stateDiagram-v2
    [*] --> Ativo: cadastrar (UC403)
    Ativo --> Inativo: desmarcar Ativo<br/>(não pode ser o próprio usuário)
    Inativo --> Ativo: marcar Ativo
```

Usuário inativo não entra no sistema e perde todas as permissões; não há exclusão.
