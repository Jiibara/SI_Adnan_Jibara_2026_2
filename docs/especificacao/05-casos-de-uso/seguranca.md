# 05.5 — Segurança (UC4xx)

## UC401 — Entrar no sistema

**Ator:** todos.

### Fluxo principal

1. Qualquer endereço do sistema sem login leva à tela "Entrar" (retornando à página pedida depois).
2. O usuário informa usuário e senha.
3. O sistema confere a senha (hash BCrypt) de um usuário **ativo** com aquele login, sem diferenciar maiúsculas.
4. Cria a sessão (cookie, válida por 8 horas, renovada com o uso) e abre a tela inicial.

**Fluxo alternativo — sair:** "Sair" no topo encerra a sessão e volta ao login.

| RN | Regra |
|---|---|
| RN101 | Usuário inativo não entra. |
| RN102 | A senha nunca é guardada nem exibida: só o hash BCrypt fica no banco. |
| RN103 | Só endereços internos são aceitos como retorno após o login (sem redirecionamento para sites externos). |
| RN104 | Esqueceu a senha: o próprio usuário recebe por e-mail um link para criar uma nova ("Esqueceu a senha?", UC406); o administrador também pode definir uma nova pelo UC403. |

| # | Mensagem |
|---|---|
| E1 | "Usuário ou senha inválidos." (mesma mensagem para usuário inexistente, inativo ou senha errada) |
| E2 | "Informe o usuário." / "Informe a senha." |

---

## UC402 — Acessar tela e executar ação

**Ator:** todos.

### Fluxo principal

1. O menu mostra, por seção, só as telas em que o usuário tem "Pesquisar".
2. Ao abrir uma tela (pelo menu ou pelo endereço), o sistema confere a permissão; sem ela mostra "Acesso negado".
3. Dentro da tela, os botões aparecem conforme as ações liberadas:

| Ação | Botões e efeitos |
|---|---|
| Pesquisar | Abrir a tela e consultar. |
| Incluir | "+ Novo" na tela e na consulta daquele cadastro (que abre o formulário completo da tela). |
| Editar | "Editar" e salvar; confirmar notas; pagar/receber contas; salvar a parte técnica da OS. |
| Excluir | "Excluir". |
| Cancelar | Cancelar notas e contas avulsas. |

4. Antes de gravar, o sistema confere a permissão de novo; mesmo um botão acionado por atalho de teclado é barrado.

| RN | Regra |
|---|---|
| RN201 | As permissões são relidas a cada troca de tela e, com a tela parada, a cada 30 segundos: permissão retirada vale sem precisar sair do sistema. Se o usuário perder acesso à tela aberta, é levado para "Acesso negado". |
| RN202 | Usuário desativado perde todas as permissões na próxima releitura. |
| RN203 | Qualquer ação marcada implica "Pesquisar". |

| # | Mensagem |
|---|---|
| E1 | "Você não tem permissão para acessar esta tela" (página Acesso negado) |
| E2 | "Você não tem permissão para [incluir/alterar/excluir/cancelar] em [tela]." |

---

## UC403 — Gerenciar usuários e permissões

**Ator:** administrador (módulo Usuários).

### Fluxo principal — novo usuário

1. Em Usuários, "+ Novo Usuário".
2. Informa login, e-mail, funcionário vinculado (opcional), senha e confirmação.
3. Preenche a **matriz de permissões** (telas agrupadas por área × Pesquisar, Incluir, Editar, Excluir, Cancelar):
   - marcando célula a célula, a linha inteira ("Todas") ou o grupo inteiro; ou
   - em "Preencher a partir de", escolhendo um **perfil pronto** (Administrador, Atendente, Técnico, Financeiro,
     Somente consulta) ou **copiando de outro usuário**, e depois ajustando.
4. Salva. Usuário e permissões são gravados na mesma transação, e o histórico registra o cadastro (UC404).

### Fluxo alternativo — editar

Igual, com o formulário preenchido; senha em branco mantém a atual (preenchida, redefine). Desmarcar "Ativo"
desativa o usuário. Não há exclusão de usuário.

| RN | Regra |
|---|---|
| RN301 | Login e e-mail únicos, gravados sem espaços nas pontas e em minúsculas; login sem espaços. |
| RN302 | Senha de 6 a 72 caracteres (limite do BCrypt). |
| RN303 | O usuário não pode desativar a si mesmo nem tirar de si a permissão de editar Usuários. |
| RN304 | Sempre deve restar ao menos um usuário **ativo** com Pesquisar e Editar em Usuários. As gravações de usuários são feitas uma por vez (trava no banco) para essa conferência valer mesmo com dois administradores salvando juntos. |
| RN305 | Cancelar só pode ser marcado nas telas que têm cancelamento (notas e contas avulsas). |
| RN306 | Usuários não são excluídos, para não perder a referência da auditoria. |

| # | Mensagem |
|---|---|
| E1 | "Já existe um usuário com esse login." / "Já existe um usuário com esse e-mail." |
| E2 | "A senha deve ter ao menos 6 caracteres." / "A senha deve ter entre 6 e 72 caracteres." |
| E3 | "A confirmação não confere com a senha." |
| E4 | "Você não pode desativar o seu próprio usuário." |
| E5 | "Você não pode remover do seu próprio usuário a permissão de alterar usuários." |
| E6 | "É preciso manter ao menos um usuário ativo com permissão para alterar usuários." |

---

## UC404 — Consultar histórico de alterações

**Ator:** administrador.

**Fluxo principal:** em Usuários, botão "Histórico" na linha do usuário. O sistema lista, do mais recente ao mais
antigo: data e hora, quem fez, tipo (Cadastro, Alteração, Senha) e o que mudou, por exemplo:

```
Usuário desativado
Senha redefinida
Clientes: + Incluir, − Excluir
Produtos: acesso removido
Notas de Entrada: acesso concedido (Pesquisar, Editar)
```

| RN | Regra |
|---|---|
| RN401 | Só grava quando algo mudou. |
| RN402 | O histórico não pode ser alterado nem apagado (bloqueado por trigger no banco). |
| RN403 | Se a tabela de histórico ainda não foi criada (`scripts/historico-permissoes.sql`), o sistema funciona normalmente e a tela avisa "Histórico não instalado". |

---

## UC405 — Alterar a própria senha

**Ator:** qualquer usuário (link "Alterar senha" no topo).

**Fluxo principal:** informa a senha atual, a nova e a confirmação. O sistema confere a atual, grava a nova e
registra no histórico "Senha alterada pelo próprio usuário".

| # | Mensagem |
|---|---|
| E1 | "A senha atual não confere." |
| E2 | "A confirmação não confere com a nova senha." |
| E3 | "A nova senha deve ter entre 6 e 72 caracteres." |

---

## UC406 — Recuperar a senha por e-mail

**Ator:** qualquer usuário, sem estar logado (link "Esqueceu a senha?" na tela Entrar).

### Fluxo principal

1. Na tela "Entrar", o usuário clica em "Esqueceu a senha?" e vai para "Recuperar senha" (`/esqueceusenha`).
2. Informa o **e-mail** do seu cadastro e clica em "Enviar link". O login (nome de usuário) não é aceito.
3. O sistema procura o usuário **ativo** com aquele e-mail (sem diferenciar maiúsculas; o e-mail é único). Se achar, gera um
   token aleatório de uso único, grava só o hash dele com validade de 30 minutos e envia um e-mail com o link
   `/redefinirsenha?token=...`.
4. A tela mostra sempre a mesma mensagem (M1), exista ou não o usuário.
5. O usuário abre o link do e-mail ("Criar nova senha"), informa a nova senha e a confirmação e clica em
   "Salvar nova senha".
6. O sistema confere o token, grava a nova senha (hash BCrypt), marca o token como usado, invalida os outros links
   pendentes do usuário e registra no histórico (UC404) "Senha redefinida pelo próprio usuário (recuperação por e-mail)".
7. Volta para "Entrar" com a mensagem M2.

### Fluxos alternativos

- **Link inválido, expirado ou já usado:** ao abrir o link (ou ao salvar, se ele venceu nesse meio-tempo) a tela mostra
  E3/E4/E5 e o link "Solicitar novo link", que volta ao passo 1.
- **Limite de pedidos atingido** (para o mesmo e-mail digitado ou do mesmo computador): E1; nenhum e-mail é enviado.

| RN | Regra |
|---|---|
| RN601 | A resposta ao pedido é sempre a mesma (M1): não revela se o e-mail existe, se está inativo, se atingiu o limite ou se o envio falhou. O e-mail é enviado em segundo plano, para o tempo de resposta também não denunciar. |
| RN602 | Usuário inativo não recebe link; se for desativado depois do pedido, o link deixa de valer. |
| RN603 | O token tem 256 bits aleatórios; no banco fica só o hash SHA-256 (tabela `recuperacao_senha`). O link vale 30 minutos e uma única vez. Usar um link invalida os demais links pendentes do usuário. |
| RN604 | Limites contra abuso, por hora (configuráveis em `RecuperacaoSenha`): no máximo 3 pedidos com o mesmo e-mail digitado e 10 por endereço IP; acima deles a tela mostra E1. O limite pelo e-mail vale exista ou não o usuário, então o aviso não revela quem está cadastrado. No banco também há no máximo 3 pedidos por usuário (reserva caso o limite em memória se perca, ex.: reinício do sistema); esse limite é silencioso (resposta M1), porque avisar revelaria que o usuário existe. |
| RN605 | A nova senha segue as regras do UC405 (6 a 72 caracteres, confirmação igual). A alteração fica registrada em nome do próprio usuário (auditoria e histórico). |
| RN606 | O link do e-mail usa o endereço configurado em `RecuperacaoSenha:UrlBase` (fora do ambiente de desenvolvimento, nunca o endereço informado pelo navegador). |

| # | Mensagem |
|---|---|
| M1 | "Se o e-mail informado estiver cadastrado e ativo, você receberá um e-mail com um link para criar uma nova senha. O link vale por 30 minutos." |
| M2 | "Senha alterada com sucesso! Entre com a nova senha." (tela Entrar) |
| E1 | "Limite de pedidos atingido. Aguarde e tente novamente mais tarde ou use o link do último e-mail recebido." |
| E2 | "Informe o e-mail." / "Informe um e-mail válido." |
| E3 | "Link de recuperação inválido. Solicite um novo link de recuperação." |
| E4 | "Este link expirou. Solicite um novo link de recuperação." |
| E5 | "Este link já foi utilizado. Solicite um novo link de recuperação." |
| E6 | "Informe a nova senha." / "A nova senha deve ter entre 6 e 72 caracteres." / "Confirme a nova senha." / "A confirmação não confere com a nova senha." |

**E-mail enviado** (assunto "KERP - Redefinição de senha"): saudação com o login, o botão "Criar nova senha" (e o
endereço por extenso), a validade (30 minutos, uso único) e o aviso "Se você não fez esse pedido, ignore este e-mail:
sua senha continua a mesma."
