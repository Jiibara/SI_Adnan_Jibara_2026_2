# 0007 — Arquivos organizados por módulo, com os namespaces de antes

**Situação:** aceita (2026-12-08). Completada pela [0010](0010-divisao-frontend-backend.md): as pastas de módulo
passaram a existir dos dois lados, em `Backend/Modulos/` e `Frontend/Modulos/`.

## Contexto

O código estava separado por camada: modelos em `Models/`, repositórios em `Repository/` (um em `Data/`), telas
em `Components/Pages/<módulo>/` e consultas em `Components/LookUps/`. Mexer em contas a pagar significava abrir
quatro pastas. As telas, os casos de uso e as permissões já eram organizados por módulo; só o resto não.

## Decisão

- Cada módulo tem uma pasta em `SistemaKaneko/Modulos/` com seus modelos, repositórios, telas e consultas:
  Localizacao, Parceiros, Funcionarios, Produtos (com os movimentos de estoque), Servicos, OrdemServico (com
  aparelhos, defeitos e situações), Compras, Fiscal, Financeiro, Usuarios e Painel.
- A pasta é por **módulo**, não por entidade: país, estado e cidade ficam juntos.
- `Components/` guarda só o que é compartilhado (componentes, layout, bases das consultas) e as telas de acesso
  (login, senha, acesso negado, erro). `Data/` guarda só `Banco.cs`.
- Os **namespaces não mudaram**: modelos continuam em `SistemaKaneko.Models` e repositórios em
  `SistemaKaneko.Data`. Todas as telas de `Modulos/` declaram `@namespace SistemaKaneko.Telas`.
- O nome de cada arquivo passou a ser o nome da classe (ex.: `NotaSaidaRepository.cs`).

## Alternativas descartadas

- **Uma pasta por entidade (`Pais/`, `Estado/`...):** cerca de 40 pastas com 2 a 4 arquivos, separando o que muda
  junto.
- **Um namespace por pasta (`SistemaKaneko.Modulos.Produtos`):** colide com as classes de mesmo nome
  (`Produtos`, `Compras`, `Usuarios`, `Modulos`), e o compilador passa a entender o nome como o namespace.
- **Só subpastas dentro de `Models/` e `Repository/`:** menos arquivos movidos, mas a tela continuaria longe do
  repositório.

## Consequências

- O `_Imports.razor` só vale para a própria pasta, então `Modulos/_Imports.razor` repete as importações e o
  `[Authorize]` de `Components/_Imports.razor`. O teste `TelasAutorizacaoTestes` falha se alguma tela ficar sem
  exigir login ou fora do namespace `SistemaKaneko.Telas`.
- Arquivo novo em `Modulos/` precisa da linha `@namespace SistemaKaneko.Telas` (se for `.razor`).
- O histórico de cada arquivo continua no Git (`git log --follow`).
