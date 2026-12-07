# 06 — Telas

## 6.1 Estrutura

```
┌──────────────┬────────────────────────────────────────────────────────┐
│ KERP         │                       usuário | Alterar senha | Sair    │
├──────────────┼────────────────────────────────────────────────────────┤
│ Início       │  Título da tela                          [+ Novo ...]   │
│              │  Descrição                                              │
│ Cadastros    │ ┌─────────────────────────────────────────────────────┐ │
│  Clientes    │ │ [Pesquisar...]                       N registro(s)  │ │
│  ...         │ ├─────────────────────────────────────────────────────┤ │
│ Produtos e   │ │ Cód. | Nome | ... | Situação |   [Editar][Excluir]  │ │
│ serviços     │ │ ...                                                 │ │
│ Ordem de     │ ├─────────────────────────────────────────────────────┤ │
│ serviço      │ │ Total: N                                            │ │
│ Compras e    │ └─────────────────────────────────────────────────────┘ │
│ fiscal       │                                                         │
│ Financeiro   │                                                         │
│ Sistema      │                                                         │
└──────────────┴────────────────────────────────────────────────────────┘
```

- **Menu lateral** por seção; só aparecem as telas liberadas para o usuário (UC402). Seções sem nenhuma tela
  liberada somem.
- **Barra superior** com o usuário logado, "Alterar senha" e "Sair".
- **Login** em tela própria, sem menu.

## 6.2 Padrões de interface

| Padrão | Como funciona |
|---|---|
| Lista | Pesquisa que filtra na hora por qualquer coluna, contador de registros, rodapé com totais. Tabelas largas rolam dentro do próprio quadro. |
| Formulário | Janela sobre a lista ("Novo ..." / "Editar ..."), com selo INSERIR/ALTERAR e "Ativo" no cabeçalho. Enter salva, Esc fecha. Campos obrigatórios com `*`. Textos em maiúsculas. |
| Fechar sem salvar | Se algo mudou, o sistema pergunta antes de fechar. |
| Campo de referência | Campo somente leitura com o nome do registro e botão "Pesquisar", que abre a consulta (UC005). |
| Consulta | Janela com lista filtrável; "+ Novo" abre o formulário completo da tela do cadastro, quando permitido. |
| Excluir | Pede confirmação; mostra aviso amigável se o registro estiver em uso. |
| Mensagens | Aviso no canto inferior direito (verde sucesso, vermelho erro), some sozinho. |
| Situação | Selo colorido: verde (ativo, conferida, paga), cinza (inativo, cancelada), amarelo (pendente), vermelho (vencida). |
| Permissões | Botões sem permissão não aparecem; telas sem permissão mostram "Acesso negado". |

## 6.3 Telas por seção

| Seção | Tela | Endereço | O que faz |
|---|---|---|---|
| — | Entrar | `/login` | UC401. |
| — | Início (painel) | `/` | UC306: cards de contas, faturamento, OS e pendências. |
| — | Alterar senha | `/minhasenha` | UC405. |
| — | Recuperar senha | `/esqueceusenha` | UC406 (sem login; link "Esqueceu a senha?" no Entrar). |
| — | Criar nova senha | `/redefinirsenha?token=...` | UC406 (sem login; link enviado por e-mail). |
| — | Acesso negado | `/acessonegado` | Aviso de tela sem permissão. |
| Cadastros | Clientes, Fornecedores, Transportadores, Veículos, Funcionários, Funções de Funcionário, Países, Estados, Cidades | `/clientes` ... | UC001, UC002. |
| Produtos e serviços | Produtos, Marcas, Modelos, Categorias de Produtos, Serviços, Procedimentos, Categorias de Serviços | `/produtos` ... | UC001, UC003. |
| Ordem de serviço | Ordens de Serviço | `/ordensservico` | UC105; "+ Nova OS" leva à Abertura. |
| | Abertura de OS | `/ordensservico/abertura[/n]` | UC101 (com número: consulta). |
| | OS Técnica | `/ordensservico/tecnica[/n]` | UC102, UC103 (lista das OS em andamento e a OS escolhida, em duas abas). |
| | Aparelhos, Tipos de Defeito, Defeitos, Situações de OS | `/aparelhos` ... | UC001. |
| Compras e fiscal | Compras | `/compras` | UC201. |
| | Notas de Entrada | `/notasentrada` | UC202–UC204. |
| | Notas de Saída / Notas de Serviço | `/notassaida`, `/notasservico` | UC205–UC207 (mesma tela, muda o tipo). |
| Financeiro | Contas a Pagar, Contas a Receber | `/contaspagar`, `/contasreceber` | UC301, UC302. |
| | Contas a Pagar Avulsas | `/contaspagaravulsa` | UC303–UC305 (filtros por fornecedor, situação e vencimento). |
| | Condições de Pagamento, Formas de Pagamento | `/condicoespagamento` ... | UC004, UC001. |
| Sistema | Usuários | `/usuarios` | UC403, UC404. |

## 6.4 Telas de documento

As telas de nota seguem um formulário em blocos:

1. **Identificação** — modelo, série, número, parceiro (fornecedor/cliente), OS ou pedido de origem.
2. **Itens** — produto/serviço, quantidade, valor, desconto, rateio, total por item.
3. **Totais e frete** — tipo de frete, transportadora, frete, seguro, outras despesas, desconto, total.
4. **Pagamento** — condição e a prévia das parcelas ("Gerar parcelas").
5. **Situação** — PENDENTE (rascunho) ou CONFERIDA (confirma ao salvar).

No cancelamento a mesma tela abre em modo leitura com o campo "Motivo do cancelamento".
