# 0008 — Banco criado e atualizado por migrações numeradas (DbUp), aplicadas como postgres

**Situação:** aceita (2026-12-09).

## Contexto

O banco era criado por `scripts/criar-banco.sql`, e cada mudança depois disso virava um script avulso de
atualização (`os-notas.sql`, `contatos.sql`, `recuperacao-senha.sql`...) rodado à mão no servidor. Nada no banco
dizia quais já tinham rodado: o código conferia a existência de tabelas (`to_regclass`) para não quebrar, e cada
mudança exigia editar dois arquivos (o `criar-banco.sql` e o script de atualização). Uma correção de dados das
compras ficou pendente justamente por isso.

## Decisão

- A estrutura vem de **migrações numeradas** em `SistemaKaneko/Backend/Migracoes/` (até 2026-12-11, `SistemaKaneko/Migracoes/`) (`0001_estrutura-inicial.sql` é o antigo
  `criar-banco.sql`; `0002_...` em diante, as mudanças). Vão embutidas no sistema.
- A biblioteca **DbUp** aplica as que faltam, em ordem, cada uma na sua transação, e anota as aplicadas na tabela
  `schemaversions`. Rodar de novo não faz nada. Migração aplicada não é editada.
- O comando **`migrar`** (`dotnet SistemaKaneko.dll migrar`, ou `scripts/migrar.ps1`) roda com a conexão do
  **postgres**, informada só na hora (variável `KERP_MIGRACAO_CONEXAO`). O sistema não migra sozinho ao iniciar,
  porque conecta como `adminkerp`, que não pode alterar a estrutura; ele só avisa no log se houver pendência.
- **Banco que já existia:** sem `schemaversions` e com tabelas, o comando confere um objeto de cada script de
  atualização antigo; se todos existem, marca a `0001` como aplicada sem rodar; se falta algum, recusa e diz qual
  script rodar, sem alterar nada.

## Alternativas descartadas

- **Flyway:** mais conhecido e confere se uma migração aplicada foi editada (checksum), mas é um programa Java à
  parte, a instalar no servidor e em cada máquina, e os testes e o aviso de pendência teriam de chamá-lo ou ler a
  tabela dele. O projeto é todo .NET; o DbUp entra como um pacote.
- **Migrar ao iniciar o sistema:** exigiria dar ao `adminkerp` o direito de alterar a estrutura, ou guardar a senha
  do postgres na configuração do site.
- **Continuar com scripts avulsos:** o problema descrito no contexto.

## Consequências

- Mudança no banco = um arquivo novo com o próximo número (o teste `MigracoesTestes` recusa buraco na numeração e
  tabela nova sem `GRANT` para `adminkerp`).
- Atualizar o servidor = publicar e rodar `migrar`; `SELECT * FROM schemaversions` mostra o estado.
- Os scripts avulsos antigos ficam em `scripts/` só como histórico para levar um banco antigo até a `0001`.
- O DbUp não confere se uma migração aplicada foi editada: isso fica por disciplina (e revisão).
