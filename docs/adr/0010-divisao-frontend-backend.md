# 0010 — Código dividido em pastas Backend/ e Frontend/, com os módulos dentro de cada uma

**Situação:** aceita (2026-12-11). Completa a [0007](0007-pastas-por-modulo.md).

## Contexto

Com a 0007, cada pasta de módulo misturava modelos, repositórios, telas e o estado das telas. Ficava fácil achar
tudo de um módulo, mas não dava para ver, pela estrutura, o que é dado e regra de negócio e o que é tela, nem
garantir que o acesso ao banco não dependesse das telas.

## Decisão

- O projeto continua **um só**, com duas pastas no topo de `SistemaKaneko/` (escolha do dono do projeto, em vez
  de dois projetos):
  - **`Backend/`**: modelos e repositórios (`Backend/Modulos/<módulo>/`), banco (`Data/`: transação com
    auditoria, listas paginadas, migrações; `Migracoes/`: scripts), regras de cálculo (`Utils/`: notas, parcelas,
    juros/multa, dinheiro, CPF/CNPJ, período), segurança sem tela (`Seguranca/`: catálogo de módulos, perfis,
    token e limite da recuperação de senha) e e-mail (`Notificacoes/`).
  - **`Frontend/`**: telas, consultas e componentes de cada módulo, com as classes de estado das telas
    (`Frontend/Modulos/<módulo>/`: `FormCompra`, `ContaAvulsa`, `FormOsTecnica`, `ParcelaNota`...), componentes
    compartilhados e layout (`Components/`), autorização das páginas e permissões do usuário logado
    (`Seguranca/`: `[Modulo]`, `PermissoesService`) e o que só a tela usa (`Utils/`: mensagens de erro do banco,
    rótulos de situação).
- Ficam na raiz só o que liga os dois e o que o ASP.NET espera ali: `Program.cs`, `wwwroot/`, `appsettings*.json`,
  `Properties/` e `scripts/`.
- **O Backend não usa nada do Frontend.** O Frontend usa o Backend. O teste `Unidade/DivisaoFrontendBackendTestes`
  lê o código e falha se um arquivo do Backend usar um tipo ou namespace do Frontend, se aparecer `.razor` no
  Backend ou se um `.cs`/`.razor` ficar fora das duas pastas.
- Os **namespaces não mudaram** (como na 0007): modelos `SistemaKaneko.Models`, repositórios `SistemaKaneko.Data`,
  telas `SistemaKaneko.Telas`, componentes `SistemaKaneko.Components` (declarado no `_Imports.razor` de
  `Frontend/Components/`, senão ganharia `.Frontend` no nome).

## Alternativas descartadas

- **Dois projetos (biblioteca Backend + projeto Web):** o compilador impediria a dependência errada, mas exige
  mudar csproj, testes e scripts; o teste de divisão cobre o mesmo risco com bem menos mudança. Fica fácil migrar
  depois: as pastas já são as fronteiras.
- **Subpastas `Telas/` e `Dados/` dentro de cada módulo:** muda menos, mas a divisão não aparece no topo do
  projeto.

## Consequências

- Mexer num módulo agora envolve duas pastas paralelas (`Backend/Modulos/Fiscal/` e `Frontend/Modulos/Fiscal/`).
- Arquivo novo: modelo, repositório ou regra de cálculo no Backend; `.razor` e estado de tela no Frontend.
- O histórico de cada arquivo continua no Git (`git log --follow`).
