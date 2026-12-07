# 05.1 — Cadastros (UC0xx)

## UC001 — Manter cadastro básico

**Objetivo:** incluir, alterar, desativar, excluir e pesquisar os cadastros simples: países, estados, cidades,
funções, funcionários, marcas, modelos, categorias de produtos e de serviços, serviços, procedimentos, aparelhos,
tipos de defeito, defeitos, situações de OS, formas de pagamento, transportadoras e veículos.

**Atores:** qualquer usuário com permissão no módulo da tela.

**Pré-condições:** usuário autenticado com "Pesquisar" no módulo.

### Pesquisar

1. O usuário abre a tela pelo menu.
2. O sistema lista os registros com código, nome, campos principais e situação (Ativo/Inativo).
3. O usuário digita na pesquisa; a lista é filtrada na hora por qualquer coluna exibida.

### Inserir

1. O usuário clica em "+ Novo [cadastro]" (visível só com permissão "Incluir").
2. O sistema abre o formulário com "Ativo" marcado.
3. O usuário preenche os campos; textos são gravados em maiúsculas.
4. Para campos que referenciam outro cadastro (ex.: país do estado), o usuário clica em "Pesquisar" e escolhe na
   consulta (UC005).
5. O usuário clica em "Cadastrar" (ou tecla Enter). O sistema valida e grava, mostra "[Cadastro] \"[nome]\"
   cadastrado com sucesso!" e atualiza a lista.

### Alterar

1. O usuário clica em "Editar" na linha (visível só com "Editar"); o formulário abre preenchido.
2. O usuário altera e clica em "Salvar alterações".

### Excluir

1. O usuário clica em "Excluir" (visível só com "Excluir"); o sistema pede confirmação.
2. Confirmado, o sistema exclui e mostra "[Cadastro] \"[nome]\" excluído com sucesso!".

### Regras de negócio

| RN | Regra |
|---|---|
| RN001 | Campos obrigatórios marcados com `*`; o formulário não é enviado sem eles. |
| RN002 | Não pode haver dois registros com o mesmo nome (sem diferenciar maiúsculas e espaços nas pontas) — ex.: dois países "BRASIL", duas UFs iguais no mesmo país, duas cidades iguais no mesmo estado, duas placas iguais. |
| RN003 | Registro inativo continua existindo e aparece nas listas, mas não é oferecido para seleção em novos cadastros. |
| RN004 | Um registro usado em outro (ex.: estado com cidades) não pode ser excluído; deve ser desativado. |
| RN005 | Estado exige país ativo; cidade exige estado ativo; modelo exige marca; defeito exige tipo de defeito. |
| RN006 | O nome da situação de OS define o efeito: contendo "fechad", "entreg", "finaliz" ou "conclu" fecha a OS; contendo "cancel" cancela (ver UC103). |
| RN007 | O defeito pode ter procedimentos sugeridos (seção "Procedimentos sugeridos" do formulário, pesquisa de procedimento, sem repetir: "Este procedimento já foi adicionado ao defeito."). Eles entram automaticamente na OS aberta com o defeito (UC101, RN105). Excluir o defeito ou o procedimento remove só a ligação. |

### Exceções

| # | Situação | Mensagem |
|---|---|---|
| E1 | Duplicidade (RN002). | "Já existe um estado cadastrado com essa UF." / "Já existe um [cadastro] cadastrado com esses dados." |
| E2 | Exclusão de registro em uso (RN004). | "O estado \"[nome]\" está em uso e não pode ser excluído." |
| E3 | Referência inativa (RN005). | "Selecione um país ativo." |
| E4 | Campo maior que o permitido. | "O nome do estado ou UF excede o limite de caracteres permitido." |

---

## UC002 — Manter cliente e fornecedor

**Objetivo:** manter clientes e fornecedores (e, com o mesmo formulário, transportadoras), pessoa física ou jurídica.

**Atores:** atendente (clientes), financeiro (fornecedores, transportadoras).

**Fluxo principal:** igual ao UC001, com os campos: tipo de pessoa (PF/PJ), nome, apelido/nome fantasia,
endereço completo com cidade (pesquisa), telefones e e-mails (vários, ver RN005), CPF ou CNPJ, RG ou inscrição
estadual, data de nascimento e sexo (PF), condição de pagamento padrão (pesquisa) e limite de crédito (clientes).

### Regras de negócio

| RN | Regra |
|---|---|
| RN001 | O tipo de pessoa define o documento: PF exige CPF válido; PJ exige CNPJ válido (dígitos verificadores conferidos; sequências repetidas como 111.111.111-11 são recusadas). |
| RN002 | CPF/CNPJ é único por cadastro (dois clientes não podem ter o mesmo documento). |
| RN003 | Telefone, CEP e documento são gravados só com os dígitos e exibidos com máscara. |
| RN004 | A cidade selecionada deve estar ativa. |
| RN005 | Cliente, fornecedor e transportadora podem ter vários telefones e vários e-mails ("+ Adicionar telefone" / "+ Adicionar e-mail"). Cada um tem tipo (telefone: comercial, residencial, celular, WhatsApp; e-mail: comercial, financeiro, compras, vendas, pessoal), o nome do contato (opcional, até 30 caracteres) e um único principal de cada (o primeiro, se nenhum for marcado). O principal é o que aparece nas listas, consultas e na OS. Telefone com DDD (10 ou 11 dígitos); e-mail com até 50 caracteres, gravado em minúsculas; o mesmo telefone ou e-mail não se repete no cadastro. |

### Exceções

| # | Situação | Mensagem |
|---|---|---|
| E1 | Documento já cadastrado. | "Já existe um cliente cadastrado com esse CPF." / "...com esse CNPJ." |
| E2 | Cidade inativa. | "Selecione uma cidade ativa." |
| E3 | Cidade ou condição excluída enquanto o formulário estava aberto. | "A cidade ou condição de pagamento selecionada não existe mais no cadastro." |
| E4 | Contato inválido (RN005). | "Telefone inválido: [telefone] (informe DDD + número)." / "E-mail inválido: [e-mail]." / "O e-mail [e-mail] passa de 50 caracteres." / "Informe o telefone ou remova a linha vazia." / "Informe o e-mail ou remova a linha vazia." |
| E5 | Contato repetido (RN005). | "O telefone [telefone] foi informado mais de uma vez." / "O e-mail [e-mail] foi informado mais de uma vez." |

---

## UC003 — Manter produto

**Objetivo:** manter os produtos (peças e acessórios).

**Fluxo principal:** igual ao UC001, com marca e categoria (pesquisa), unidade, preço de compra e preço de venda.
A lista mostra também o **saldo em estoque** e o **custo médio**.

### Regras de negócio

| RN | Regra |
|---|---|
| RN001 | Saldo e custo médio **não são editáveis**: são alterados só pela confirmação e cancelamento de notas (UC203, UC204, UC205, UC206). Assim um formulário aberto há tempo não sobrescreve o estoque. |
| RN002 | Não pode haver dois produtos com o mesmo nome na mesma marca. |
| RN003 | Produto com movimento de estoque ou usado em nota/OS não pode ser excluído; deve ser desativado. |

---

## UC004 — Manter condição de pagamento

**Objetivo:** definir como uma nota é parcelada.

**Fluxo principal:**

1. O usuário informa nome, número de parcelas, juros (%), multa (%) e desconto (%).
2. O sistema monta a tabela de parcelas; para cada uma o usuário informa percentual, dias após a emissão e
   forma de pagamento (pesquisa).
3. O sistema mostra a soma dos percentuais e alerta enquanto não for 100%.
4. O usuário salva; o sistema grava a condição e as parcelas na mesma transação.

### Regras de negócio

| RN | Regra |
|---|---|
| RN001 | A soma dos percentuais das parcelas deve ser 100%. |
| RN002 | Toda parcela precisa de percentual, dias e forma de pagamento. |
| RN003 | Os dias devem ser crescentes de uma parcela para a seguinte. |
| RN004 | Juros (% ao mês, proporcional aos dias), multa e desconto são calculados automaticamente no pagamento das contas avulsas (UC304); nas contas de nota a tela apenas exibe essas regras. |

### Exceções

| # | Situação | Mensagem |
|---|---|---|
| E1 | Nenhuma parcela. | "A condição de pagamento precisa ter ao menos uma parcela para ser salva." |
| E2 | Quantidade diferente da informada. | "O número de parcelas configurado não corresponde às parcelas enviadas." |
| E3 | Parcela incompleta. | "Uma ou mais parcelas possuem dados inválidos ou não têm forma de pagamento selecionada." |
| E4 | Soma diferente de 100%. | "A soma dos percentuais das parcelas deve ser 100%." |

---

## UC005 — Pesquisar e cadastrar pela consulta

**Objetivo:** selecionar um registro relacionado (cliente, produto, cidade, condição...) sem sair do formulário e,
se ele não existir, cadastrá-lo ali mesmo.

**Fluxo principal:**

1. Em um formulário, o usuário clica em "Pesquisar" ao lado do campo.
2. O sistema abre a consulta com a lista filtrável.
3. O usuário escolhe um registro; a consulta fecha e o campo é preenchido.

**Fluxo alternativo — cadastrar:**

1. Na consulta, o usuário clica em "+ Novo [cadastro]" (visível só com "Incluir" no módulo daquele cadastro).
2. Abre, por cima da consulta, o mesmo formulário da tela daquele cadastro, completo (todas as seções e campos,
   validações e mensagens iguais às da tela, inclusive as consultas dos campos dele).
3. O usuário preenche e salva; o novo registro já volta selecionado e a consulta fecha.
4. Se o registro foi salvo como inativo, ele não é selecionado: o sistema avisa "Cadastro concluído como inativo:
   ative-o para poder selecioná-lo."
5. Ao fechar o formulário sem salvar (Cancelar, Esc ou clique fora), volta para a consulta; se algo foi
   preenchido, pede confirmação "Fechar sem salvar?".

**Regra:** selecionar um registro na consulta não exige permissão no módulo dele (o atendente escolhe o produto da
OS sem ter acesso à tela de Produtos); cadastrar exige.
