# 10 — Requisitos Não Funcionais

## 10.1 Segurança

| RNF | Requisito | Como é atendido |
|---|---|---|
| RNF01 | Toda tela exige autenticação. | `[Authorize]` global; só o login é anônimo. Sessão por cookie (`kaneko.auth`, 8 h, renovada com o uso). |
| RNF02 | Senhas nunca em texto. | Hash BCrypt (custo 11); senha de 6 a 72 caracteres. O hash não sai do repositório. |
| RNF03 | Controle de acesso por tela e por ação. | Atributo `[Modulo]` em cada página (vale no carregamento e na navegação) e checagem antes de cada gravação. |
| RNF04 | Revogação imediata. | Permissões relidas a cada navegação e a cada 30 s; usuário inativo perde tudo. |
| RNF05 | Sem injeção de SQL. | Todo SQL usa parâmetros (Npgsql); nomes de tabela só vêm de constantes do código. |
| RNF06 | Sem redirecionamento aberto. | Após o login só se aceita retorno para endereço interno. |
| RNF07 | Mínimo privilégio no banco. | A aplicação conecta como `adminkerp`, que só tem SELECT/INSERT/UPDATE/DELETE; as tabelas pertencem ao `postgres`. |
| RNF08 | Recuperação de senha segura. | Link por e-mail com token aleatório de 256 bits, guardado só como hash SHA-256, válido por 30 min e uma única vez; resposta igual exista ou não o usuário; limite por usuário e por IP; senha do SMTP fora do código (user-secrets / variável de ambiente). |

## 10.2 Integridade e auditoria

| RNF | Requisito | Como é atendido |
|---|---|---|
| RNF10 | Operações de várias etapas são tudo-ou-nada. | Confirmar/cancelar notas (estoque + contas + situação) rodam numa única transação. |
| RNF11 | Sem perda por concorrência. | A situação é conferida depois de travar a linha (`SELECT ... FOR UPDATE`); numeração de notas e alterações de usuários usam trava do banco (advisory lock). |
| RNF12 | Estoque consistente. | Saldo e custo médio só mudam por `MovimentoEstoqueRepository`; cada movimento guarda o antes e o depois, o que permite desfazer. Sem saldo negativo. |
| RNF13 | Unicidade garantida pelo banco. | Índices únicos (nomes sem diferenciar maiúsculas, CPF/CNPJ, placas, uma nota ativa por OS e tipo) — `scripts/indices-unicos.sql`. |
| RNF14 | Auditoria em todas as tabelas. | Trigger `trg_set_data_alteracao` grava data de criação, data e usuário da última alteração, a partir do usuário logado (`app.current_user_id`). |
| RNF15 | Histórico imutável de permissões. | `historico_permissoes` recusa UPDATE/DELETE por trigger. |
| RNF16 | Regras de negócio no servidor. | Toda regra é validada no repositório, não só na tela; violação gera mensagem clara em português. |

## 10.3 Desempenho

| RNF | Requisito | Como é atendido |
|---|---|---|
| RNF20 | Listas abrem em menos de 2 s com o volume de uma loja (milhares de registros). | Consultas diretas com JOIN; cadastros filtrados na memória da página; notas, contas e OS paginadas no banco (50 por página, pesquisa e total no SQL). |
| RNF21 | Campos de referência não carregam listas inteiras. | `CampoReferencia` busca só o registro escolhido. |
| RNF22 | O painel não atrasa a tela inicial. | Os blocos são consultados em paralelo, cada um com sua conexão. |

## 10.4 Usabilidade

| RNF | Requisito | Como é atendido |
|---|---|---|
| RNF30 | Interface em português do Brasil. | Textos, datas e valores em pt-BR (cultura forçada no servidor). |
| RNF31 | Padrão único entre telas. | Componentes compartilhados (lista, formulário, consulta, confirmação, aviso) e tema único em `cadastros.css`. |
| RNF32 | Teclado. | Enter salva e Esc fecha os formulários. |
| RNF33 | Mensagens úteis. | Erros de banco (duplicidade, registro em uso, tamanho) viram mensagens explicando o que fazer. |
| RNF34 | Evitar perda de digitação. | Confirmação ao fechar formulário alterado. |

## 10.5 Manutenção e portabilidade

| RNF | Requisito | Como é atendido |
|---|---|---|
| RNF40 | Código organizado por camadas. | Modelos (`Models`), acesso a dados (`Repository`/`Data`), segurança (`Seguranca`), telas (`Components`). Ver [08](08-diagramas-classe.md). |
| RNF41 | Regras críticas testadas automaticamente. | Projeto `SistemaKaneko.Tests`: testes de unidade e de integração contra um banco de testes (`kerp_teste`). |
| RNF42 | Banco reproduzível. | Migrações numeradas (`Backend/Migracoes/`, DbUp) criam toda a estrutura, sem dados, e atualizam bancos existentes; a tabela `schemaversions` registra as aplicadas; `banco-local.ps1` e `banco-teste.ps1` recriam os bancos. |
| RNF43 | Documentação atualizável. | Dicionário de dados gerado do banco (`scripts/dicionario-de-dados.sql`). |
| RNF44 | Plataforma. | .NET 8 (Blazor Server) e PostgreSQL; roda em Windows ou Linux; cliente é qualquer navegador moderno. |
