# 04 — Requisitos Funcionais

Cada requisito aponta para o caso de uso que o detalha. Prioridade: **E** essencial, **I** importante, **D** desejável.

## Cadastros

| RF | Requisito | Prioridade | Caso de uso |
|---|---|---|---|
| RF01 | Manter países, estados e cidades (estado pertence a um país; cidade a um estado). | E | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF02 | Manter clientes pessoa física ou jurídica, com CPF/CNPJ validado, endereço, vários telefones e e-mails (um principal de cada), condição de pagamento padrão e limite de crédito. | E | [UC002](05-casos-de-uso/cadastros.md#uc002--manter-cliente-e-fornecedor) |
| RF03 | Manter fornecedores e transportadoras (com veículos), com CPF/CNPJ validado e vários telefones e e-mails (um principal de cada). | E | [UC002](05-casos-de-uso/cadastros.md#uc002--manter-cliente-e-fornecedor) |
| RF04 | Manter funções e funcionários (função, admissão, salário, CNH). | I | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF05 | Manter marcas, modelos e categorias de produtos e serviços. | E | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF06 | Manter produtos com preço de compra e venda; o saldo e o custo médio são apenas consultados. | E | [UC003](05-casos-de-uso/cadastros.md#uc003--manter-produto) |
| RF07 | Manter serviços (com valor padrão) e procedimentos técnicos. | E | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF08 | Manter formas de pagamento e condições de pagamento com parcelas (percentual, dias, forma), juros, multa e desconto. | E | [UC004](05-casos-de-uso/cadastros.md#uc004--manter-condição-de-pagamento) |
| RF09 | Manter aparelhos, tipos de defeito, defeitos (com os procedimentos sugeridos para cada um) e situações de OS. | E | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF10 | Cadastrar um registro relacionado sem sair da tela atual (o formulário completo do cadastro abre dentro da pesquisa). | I | [UC005](05-casos-de-uso/cadastros.md#uc005--pesquisar-e-cadastrar-pela-consulta) |
| RF11 | Impedir cadastros duplicados (nome, CPF/CNPJ, placa) e exclusão de registros em uso. | E | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |
| RF12 | Desativar registros sem excluí-los; inativos não aparecem para seleção. | I | [UC001](05-casos-de-uso/cadastros.md#uc001--manter-cadastro-básico) |

## Ordem de serviço

| RF | Requisito | Prioridade | Caso de uso |
|---|---|---|---|
| RF13 | Abrir OS com cliente, aparelho, modelo, defeitos relatados, acessórios, atendente e situação inicial; os procedimentos sugeridos dos defeitos entram automaticamente no checklist. | E | [UC101](05-casos-de-uso/ordem-servico.md#uc101--abrir-ordem-de-serviço) |
| RF14 | Registrar a parte técnica: serviços (com técnico), peças (com aprovação do cliente), procedimentos, dados do equipamento e situação. | E | [UC102](05-casos-de-uso/ordem-servico.md#uc102--registrar-a-parte-técnica) |
| RF15 | Bloquear alterações em OS fechada ou cancelada. | E | [UC103](05-casos-de-uso/ordem-servico.md#uc103--fechar-ou-cancelar-a-os) |
| RF16 | Gerar nota de serviço e nota de saída a partir de uma OS fechada, no máximo uma ativa de cada tipo. | E | [UC104](05-casos-de-uso/ordem-servico.md#uc104--faturar-a-os) |
| RF17 | Consultar OS por número, cliente, aparelho, técnico ou situação; excluir OS. | I | [UC105](05-casos-de-uso/ordem-servico.md#uc105--consultar-e-excluir-os) |

## Compras e fiscal

| RF | Requisito | Prioridade | Caso de uso |
|---|---|---|---|
| RF20 | Registrar pedidos de compra com itens, previsão de entrega e situação. | I | [UC201](05-casos-de-uso/compras-fiscal.md#uc201--registrar-pedido-de-compra) |
| RF21 | Lançar nota de entrada (manual ou a partir de um pedido) com itens, frete, seguro, outras despesas e desconto, rateados entre os itens. | E | [UC202](05-casos-de-uso/compras-fiscal.md#uc202--lançar-nota-de-entrada) |
| RF22 | Confirmar a nota de entrada: somar o estoque, recalcular o custo médio e gerar as contas a pagar. | E | [UC203](05-casos-de-uso/compras-fiscal.md#uc203--confirmar-nota-de-entrada) |
| RF23 | Cancelar nota de entrada com motivo, desfazendo estoque e contas. | E | [UC204](05-casos-de-uso/compras-fiscal.md#uc204--cancelar-nota-de-entrada) |
| RF24 | Emitir nota de saída de produtos com numeração automática; confirmar baixa o estoque e gera contas a receber. | E | [UC205](05-casos-de-uso/compras-fiscal.md#uc205--emitir-nota-de-saída-de-produtos) |
| RF25 | Cancelar nota de saída com motivo, devolvendo o estoque e cancelando as contas. | E | [UC206](05-casos-de-uso/compras-fiscal.md#uc206--cancelar-nota-de-saída-ou-de-serviço) |
| RF26 | Emitir nota de serviço (sem estoque), manual ou a partir de uma OS; confirmar gera contas a receber. | E | [UC207](05-casos-de-uso/compras-fiscal.md#uc207--emitir-nota-de-serviço) |

## Financeiro

| RF | Requisito | Prioridade | Caso de uso |
|---|---|---|---|
| RF27 | Listar contas a pagar por nota, fornecedor, vencimento e situação; registrar o pagamento de uma parcela, com cálculo automático de juros, multa e desconto. | E | [UC301](05-casos-de-uso/financeiro.md#uc301--pagar-parcela-de-nota-de-entrada) |
| RF28 | Listar contas a receber e registrar o recebimento de uma parcela, com cálculo automático de juros, multa e desconto. | E | [UC302](05-casos-de-uso/financeiro.md#uc302--receber-parcela) |
| RF29 | Lançar contas a pagar avulsas (sem nota), em parcelas geradas pela condição de pagamento. | E | [UC303](05-casos-de-uso/financeiro.md#uc303--lançar-conta-a-pagar-avulsa) |
| RF30 | Pagar conta avulsa com cálculo automático de juros, multa e desconto; cancelar conta avulsa sem pagamento. | E | [UC304](05-casos-de-uso/financeiro.md#uc304--pagar-conta-avulsa), [UC305](05-casos-de-uso/financeiro.md#uc305--cancelar-conta-avulsa) |
| RF31 | Mostrar na tela inicial as contas vencidas e a vencer em 7 dias, o faturamento do mês, as OS em andamento e as pendências. | I | [UC306](05-casos-de-uso/financeiro.md#uc306--consultar-o-painel) |

## Segurança

| RF | Requisito | Prioridade | Caso de uso |
|---|---|---|---|
| RF32 | Autenticar por usuário (sem diferenciar maiúsculas) e senha; recusar usuário inativo. | E | [UC401](05-casos-de-uso/seguranca.md#uc401--entrar-no-sistema) |
| RF33 | Liberar cada tela e cada ação (pesquisar, incluir, editar, excluir, cancelar) por usuário; esconder do menu e bloquear o que não for permitido. | E | [UC402](05-casos-de-uso/seguranca.md#uc402--acessar-tela-e-executar-ação) |
| RF34 | Cadastrar e editar usuários com a matriz de permissões, preenchida por perfil pronto ou copiada de outro usuário; desativar em vez de excluir. | E | [UC403](05-casos-de-uso/seguranca.md#uc403--gerenciar-usuários-e-permissões) |
| RF35 | Registrar histórico (somente inclusão) das alterações de usuários e permissões. | I | [UC404](05-casos-de-uso/seguranca.md#uc404--consultar-histórico-de-alterações) |
| RF36 | Permitir que o usuário troque a própria senha, confirmando a atual. | E | [UC405](05-casos-de-uso/seguranca.md#uc405--alterar-a-própria-senha) |
| RF37 | Registrar em todas as tabelas quem fez a última alteração e quando. | E | [10 — RNF](10-requisitos-nao-funcionais.md#102-integridade-e-auditoria) |
| RF38 | Permitir que o usuário que esqueceu a senha crie uma nova por um link de uso único enviado ao seu e-mail, válido por 30 minutos, sem revelar quais usuários ou e-mails existem. | I | [UC406](05-casos-de-uso/seguranca.md#uc406--recuperar-a-senha-por-e-mail) |
