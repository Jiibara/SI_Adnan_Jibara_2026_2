# KERP — Sistema de Gestão para Assistência Técnica

Sistema web de gestão (ERP) para a assistência técnica de informática **Kaneko**: cadastros, ordem de serviço,
compras, notas fiscais de entrada, saída e serviço, estoque com custo médio, contas a pagar e a receber, usuários e
permissões por tela. Projeto acadêmico (Estágio II) cuja especificação completa está em
[`docs/especificacao/`](docs/especificacao/).

**Tecnologias:** .NET 8 · Blazor Web App (Interactive Server) · PostgreSQL · Npgsql (SQL escrito à mão, sem ORM) ·
BCrypt · xUnit.

## Funcionalidades

- **Cadastros** — países, estados, cidades, clientes e fornecedores (PF/PJ com CPF/CNPJ validado), transportadoras e
  veículos, funções e funcionários, marcas, modelos, categorias, produtos, serviços, procedimentos, aparelhos,
  defeitos, situações de OS, formas e condições de pagamento (parcelas com percentual, dias, juros, multa e
  desconto). Cadastro rápido dentro das consultas, sem sair do formulário.
- **Ordem de serviço** — abertura no balcão (cliente, aparelho, defeitos relatados, acessórios, atendente) e parte
  técnica na bancada (serviços, peças com aprovação do cliente, procedimentos, dados do equipamento). OS fechada fica
  somente para consulta e pode ser faturada.
- **Compras e fiscal** — pedido de compra; nota de entrada com rateio de frete, seguro e despesas; nota de saída de
  produtos e nota de serviço com numeração automática, inclusive geradas a partir de uma OS fechada.
- **Estoque** — saldo e custo médio ponderado movidos só pela confirmação e cancelamento das notas, com histórico
  dos movimentos (saldo e custo antes/depois) e sem saldo negativo.
- **Financeiro** — contas a pagar e a receber geradas pela condição de pagamento ao confirmar a nota; contas a pagar
  avulsas com cálculo automático de juros, multa e desconto.
- **Painel** — tela inicial com contas vencidas e a vencer, faturamento do mês, OS em andamento e pendências,
  mostrando só o que o usuário pode ver.
- **Segurança** — login com senha BCrypt; permissões por tela e por ação (pesquisar, incluir, editar, excluir,
  cancelar); perfis prontos (Administrador, Atendente, Técnico, Financeiro, Somente consulta); revogação que vale sem
  precisar sair; histórico imutável das alterações de usuários; troca da própria senha.
- **Auditoria** — todas as tabelas registram quem fez a última alteração e quando (trigger no banco).

## Estrutura do repositório

```
├── SistemaKaneko/                  Aplicação (Blazor Server)
│   ├── Modulos/                    Um por módulo: modelos, repositórios (Npgsql), telas e consultas
│   │   ├── Localizacao/            Países, estados, cidades
│   │   ├── Parceiros/              Clientes, fornecedores, transportadores, veículos, contatos
│   │   ├── Funcionarios/           Funcionários e funções
│   │   ├── Produtos/               Produtos, marcas, modelos, categorias e movimentos de estoque
│   │   ├── Servicos/               Serviços, procedimentos, categorias
│   │   ├── OrdemServico/           OS (abertura, técnica), aparelhos, defeitos, situações
│   │   ├── Compras/                Pedidos de compra
│   │   ├── Fiscal/                 Notas de entrada, saída e serviço
│   │   ├── Financeiro/             Condições e formas de pagamento, contas a pagar e a receber
│   │   ├── Usuarios/               Usuários, permissões, recuperação de senha
│   │   └── Painel/                 Tela inicial
│   ├── Components/                 Componentes compartilhados, layout, login e base das consultas
│   ├── Data/                       Transação com auditoria (Banco.cs) e migrações do banco (Migracoes.cs)
│   ├── Migracoes/                  Scripts numerados que criam e atualizam o banco (0001_..., 0002_...)
│   ├── Seguranca/                  Catálogo de módulos, perfis, permissões e autorização por tela
│   ├── Utils/                      CPF/CNPJ, formatação, textos
│   ├── wwwroot/                    CSS (tema em css/cadastros.css) e JavaScript
│   └── scripts/                    Scripts de apoio ao banco (ver tabela abaixo)
├── SistemaKaneko.Tests/            Testes automáticos (xUnit)
│   ├── Unidade/                    Regras puras (CPF/CNPJ, perfis, histórico, situação da OS)
│   └── Integracao/                 Regras no banco (notas, estoque, parcelas, usuários)
└── docs/
    ├── especificacao/              Especificação: requisitos, casos de uso, DER, dicionário, diagramas
    ├── adr/                        Decisões de arquitetura (o que foi decidido e por quê)
    └── glossario.md                Termos do negócio e como aparecem no sistema
```

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL](https://www.postgresql.org/download/) 16 ou mais novo (os scripts usam o caminho do PostgreSQL 18
  no Windows; mude com o parâmetro `-PgBin` se for outro).
- Windows PowerShell (para os scripts `.ps1`) — ou rode os `.sql` direto com `psql`.

## Configuração do banco

A estrutura do banco é feita por **migrações** (DbUp): scripts numerados em `SistemaKaneko/Migracoes/`
(`0001_estrutura-inicial.sql` cria tabelas, view, funções, triggers de auditoria, índices e permissões do usuário
da aplicação; os seguintes mudam o que for preciso). O comando `migrar` aplica, em ordem, os que ainda não rodaram e
anota cada um na tabela `schemaversions`. Nenhum dado de exemplo é inserido.

1. **Crie o banco local.** O script pede a senha do usuário `postgres`, cria o usuário da aplicação (`adminkerp`) e o
   banco `kerp` vazio:

   ```powershell
   cd SistemaKaneko
   powershell -ExecutionPolicy Bypass -File scripts\banco-local.ps1
   ```

   Use `-Recriar` para apagar e criar de novo. Sem o PowerShell, crie o banco vazio e aplique as migrações com a
   conexão do `postgres`:
   `KERP_MIGRACAO_CONEXAO="Host=127.0.0.1;Database=kerp;Username=postgres;Password=..." dotnet run -- migrar`.

2. **Crie o primeiro usuário.** A senha é gravada em BCrypt pela extensão `pgcrypto`, que o script já instala:

   ```sql
   INSERT INTO usuarios (usuario, email, senha)
   VALUES ('admin', 'seu-email@exemplo.com', crypt('troque-esta-senha', gen_salt('bf', 11)));
   ```

3. **Suba o sistema uma vez** (próxima seção). Na inicialização ele preenche a tabela `modulos` com as telas do
   catálogo de permissões.

4. **Dê todas as permissões ao `admin`:**

   ```powershell
   & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h 127.0.0.1 -U adminkerp -d kerp -f scripts/permissoes-admin.sql
   ```

   Os demais cadastros (países, estados, cidades, formas e condições de pagamento, situações de OS...) são feitos
   pelas telas do sistema.

### Conexão

A conexão fica em `ConnectionStrings:Padrao`. Os perfis de execução (`Properties/launchSettings.json`):

| Perfil | Banco | Uso |
|---|---|---|
| `local` | `localhost:5432/kerp` | Banco local criado pelo `banco-local.ps1`. |
| `http` / `https` | `127.0.0.1:5434/kerp` (`appsettings.Development.json`) | Servidor da faculdade, acessado por túnel SSH. |

Os `appsettings` não têm senha. Para os perfis `http`/`https`, guarde a conexão completa no user-secrets (fica só na
sua máquina):

```powershell
cd SistemaKaneko
dotnet user-secrets set "ConnectionStrings:Padrao" "Host=127.0.0.1;Port=5434;Database=kerp;Username=adminkerp;Password=<senha>"
```

Em produção, defina a variável de ambiente `ConnectionStrings__Padrao`. O perfil `local` e os testes usam a senha de
desenvolvimento `kerp`, que o `banco-local.ps1` cria só no PostgreSQL da sua máquina.

## Como executar

```powershell
cd SistemaKaneko
dotnet run --launch-profile local
```

Abra http://localhost:5028 e entre com o usuário criado no passo 2 da configuração do banco.

## Usuários e permissões

- **Usuários** (menu Sistema) cria e edita usuários e a matriz de permissões: telas agrupadas por área × Pesquisar,
  Incluir, Editar, Excluir, Cancelar. "Preencher a partir de" aplica um perfil pronto ou copia de outro usuário.
- O menu mostra só as telas liberadas; os botões aparecem conforme as ações; endereço sem permissão mostra "Acesso
  negado". Mudanças de permissão valem em até 30 segundos, sem sair do sistema.
- Ninguém desativa a si mesmo, e sempre resta um usuário capaz de gerenciar usuários. Usuários são desativados, nunca
  excluídos.
- Esqueceu a senha: "Esqueceu a senha?" no login envia um link para o e-mail do usuário (seção `Email` do
  appsettings); o administrador também pode definir uma nova em Usuários > Editar.
- Tela nova precisa entrar no catálogo `Seguranca/ModulosSistema.cs`, receber `@attribute [Modulo(...)]` e ir para o
  menu (`Components/Layout/NavMenu.razor`); depois rode de novo `scripts/permissoes-admin.sql`.

## Testes automáticos

O projeto `SistemaKaneko.Tests` tem dois grupos:

| Grupo | O que testa | Banco |
|---|---|---|
| `Unidade` | CPF/CNPJ, perfis de permissão, texto do histórico, regra de situação da OS. | Não precisa. |
| `Integracao` | Confirmar nota de entrada (estoque, custo médio ponderado, parcelas e arredondamento); cancelar (desfaz estoque e contas; bloqueia com parcela paga ou movimento posterior); nota de saída (baixa, sem saldo negativo, contas a receber, cancelamento); usuários (login sem diferenciar maiúsculas, inativo, senha, travas do próprio usuário). | `kerp_teste` |

1. Crie o banco de testes (vazio, montado pelas migrações; cada teste cria os próprios dados). Rode de novo para
   voltar ao estado inicial. Pede a senha do `postgres`:

   ```powershell
   cd SistemaKaneko
   powershell -ExecutionPolicy Bypass -File scripts\banco-teste.ps1
   ```

2. Rode os testes na raiz do repositório:

   ```powershell
   dotnet test
   ```

Sem o `kerp_teste`, os testes de integração são **pulados** (não falham) com a instrução de como criar o banco.
Para usar outro banco, defina `KERP_TESTE_CONEXAO`; por segurança os testes só rodam em banco com "teste" no nome.
O `kerp_teste` precisa estar com todas as migrações; se faltar alguma, os testes de integração também são pulados.
Os testes do próprio comando `migrar` criam e apagam um banco `kerp_teste_migracao` e só rodam com a variável
`KERP_TESTE_POSTGRES` (conexão do `postgres`).

## Scripts de banco (`SistemaKaneko/scripts`)

| Script | Para que serve | Rodar como |
|---|---|---|
| `migrar.ps1` | Aplica as migrações pendentes (`-Banco`, `-Porta 5434` para o servidor pelo túnel). | senha do `postgres` |
| `banco-local.ps1` | Cria um banco local vazio e aplica as migrações (`-Banco`, `-Recriar`). | senha do `postgres` |
| `banco-teste.ps1` | Cria/recria o `kerp_teste` para os testes. | senha do `postgres` |
| `permissoes-admin.sql` | Dá ao `admin` todas as permissões. | `adminkerp` |
| `dicionario-de-dados.sql` | Gera `docs/especificacao/07-dicionario-de-dados.md` a partir do banco. | `adminkerp` |
| `os-notas.sql`, `indices-unicos.sql`, `historico-permissoes.sql`, `recuperacao-senha.sql`, `obrigatorios-not-null.sql`, `defeitos-procedimentos.sql`, `contatos.sql` | Histórico, de antes das migrações: levam um banco antigo até a estrutura da `0001` (rodar nessa ordem). Um banco novo já sai com tudo isso. | `postgres` |

**Mudança no banco = migração nova** em `SistemaKaneko/Migracoes/` com o próximo número (ex.:
`0003_nome-da-mudanca.sql`); tabela ou sequência nova leva `GRANT` para `adminkerp` no mesmo script. Uma migração
já aplicada não é editada: a correção vai numa migração nova.

**Servidor:** depois de publicar uma versão nova, rode `scripts\migrar.ps1 -Porta 5434` (pelo túnel) ou, no próprio
servidor, `KERP_MIGRACAO_CONEXAO="...;Username=postgres;Password=..." dotnet SistemaKaneko.dll migrar`. Na primeira
vez, num banco criado antes das migrações, o comando confere que ele tem a estrutura da `0001` (todos os scripts de
atualização acima aplicados) e só a marca como aplicada; se faltar algo, diz qual script rodar e não muda nada. Ao
iniciar, o sistema avisa no log se houver migração pendente (ele não migra sozinho: conecta como `adminkerp`, que não
pode alterar a estrutura).

## Documentação

| Documento | |
|---|---|
| [Especificação (índice)](docs/especificacao/README.md) | Visão geral e rastreabilidade. |
| [Requisitos funcionais](docs/especificacao/04-requisitos-funcionais.md) · [Casos de uso](docs/especificacao/05-casos-de-uso/) | O que o sistema faz, com as regras e mensagens. |
| [DER](docs/especificacao/03-der.md) · [Dicionário de dados](docs/especificacao/07-dicionario-de-dados.md) | Modelo de dados. |
| [Classes](docs/especificacao/08-diagramas-classe.md) · [Sequência](docs/especificacao/09-diagramas-sequencia.md) · [Estados](docs/especificacao/11-maquinas-de-estados.md) | Diagramas. |
| [Requisitos não funcionais](docs/especificacao/10-requisitos-nao-funcionais.md) | Segurança, integridade, desempenho. |
| [Glossário](docs/glossario.md) | Termos do negócio (OS, aparelho, equipamento, notas, parcelas...). |
| [Decisões de arquitetura](docs/adr/README.md) | Regras não óbvias e por que foram escolhidas. |
| [`SistemaKaneko/Components/README.md`](SistemaKaneko/Components/README.md) | Componentes de tela e exemplos de uso. |

## Licença

Projeto acadêmico, sem licença de uso comercial.
