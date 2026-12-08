# 09 — Diagramas de Sequência

## 9.1 Confirmar nota de entrada (UC203)

```mermaid
sequenceDiagram
    actor U as Financeiro
    participant T as NotasEntradaPagina
    participant N as NotaEntradaRepository
    participant B as Banco (transação)
    participant E as MovimentoEstoqueRepository
    participant C as ContaPagarRepository
    participant DB as PostgreSQL

    U->>T: Salvar com situação CONFERIDA
    T->>T: SemPermissao(NOTAS_ENTRADA, Editar)?
    T->>N: AtualizarAsync(nota) (grava PENDENTE)
    T->>N: ConfirmarAsync(numero, modelo, serie, fornecedor)
    N->>B: TransacaoAsync
    B->>DB: BEGIN + set_config(app.current_user_id)
    N->>DB: SELECT ... FOR UPDATE (trava a nota)
    alt situação diferente de PENDENTE
        N-->>T: "A nota não pode ser confirmada porque está com situação X."
    end
    loop cada item
        N->>E: RegistrarEntradaAsync(produto, quantidade, custo final)
        E->>DB: SELECT saldo, custo_medio FOR UPDATE
        E->>DB: INSERT movimento (saldo/custo antes e depois)
        E->>DB: UPDATE produtos SET saldo, custo_medio
    end
    N->>C: GerarContasDaNotaAsync(condição, total, emissão)
    C->>DB: SELECT parcelas da condição
    C->>DB: INSERT contas_pagar (uma por parcela)
    N->>DB: UPDATE notas_entrada SET situacao = CONFERIDA
    B->>DB: COMMIT
    Note over B,DB: qualquer erro → ROLLBACK (nada é gravado)
    T-->>U: "Nota ... salva e confirmada"
```

## 9.2 Faturar uma OS (UC104 + UC207)

```mermaid
sequenceDiagram
    actor U as Financeiro
    participant T as NotaSaidaTela (Serviço)
    participant L as OsFaturamentoLookup
    participant O as OrdemServicoRepository
    participant N as NotaSaidaRepository
    participant R as ContasReceberRepository
    participant DB as PostgreSQL

    U->>T: + Nova Nota → Pesquisar OS
    T->>L: abrir consulta
    L->>O: ListarFaturaveisAsync(SERVICO)
    O->>DB: OS com serviços e sem nota de serviço ativa
    O-->>L: só as fechadas e não canceladas
    U->>L: escolhe a OS
    L-->>T: cliente + serviços da OS
    U->>T: condição de pagamento, situação CONFERIDA, Salvar
    T->>N: InserirAsync(nota com NumeroOs)
    N->>DB: advisory lock + próximo número (modelo/série)
    N->>DB: OS FOR UPDATE: fechada? mesmo cliente? já tem nota?
    N->>DB: INSERT notas_saida + servicos_nf_saida
    T->>N: ConfirmarAsync(...)
    N->>R: GerarContasDaNotaAsync(...)
    R->>DB: INSERT contas_receber
    N->>DB: UPDATE situacao = CONFERIDA
    T-->>U: nota gravada, OS sai da lista de faturáveis
```

## 9.3 Pagar uma parcela (UC301)

```mermaid
sequenceDiagram
    actor U as Financeiro
    participant T as ContasPagarPagina
    participant C as ContaPagarRepository
    participant DB as PostgreSQL

    U->>T: Pagar (parcela)
    T-->>U: formulário com valor, regras da condição
    U->>T: data, forma, desconto/juros/multa → Confirmar
    T->>T: SemPermissao(CONTAS_PAGAR, Editar)?
    T->>C: PagarAsync(chave, parcela, data, forma, valores)
    C->>DB: SELECT valor_original, situacao FOR UPDATE
    alt situação diferente de PENDENTE
        C-->>T: "A conta a pagar não pode ser paga porque está com situação X."
    end
    C->>DB: UPDATE contas_pagar SET situacao = PAGA, valor_pago, data, forma
    T-->>U: "Pagamento registrado"
```

## 9.4 Login e abertura de uma tela (UC401 + UC402)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant L as Login (SSR)
    participant UR as UsuariosRepository
    participant R as Router / AuthorizeRouteView
    participant H as ModuloHandler
    participant P as PermissoesService
    participant DB as PostgreSQL

    U->>L: usuário + senha
    L->>UR: AutenticarAsync
    UR->>DB: SELECT ... WHERE lower(usuario)=lower(@u) AND ativo
    UR->>UR: BCrypt.Verify
    UR-->>L: usuário (sem o hash)
    L-->>U: cookie kaneko.auth + redireciona para /
    U->>R: navega para /notasentrada
    R->>H: política MODULO:NOTAS_ENTRADA
    H->>P: CarregarAsync (relê se passou de 2 s)
    P->>DB: permissões do usuário ativo
    alt sem Pesquisar
        R-->>U: Acesso negado
    else com Pesquisar
        R-->>U: tela, com botões conforme Pode(modulo, ação)
    end
    loop a cada 30 s
        P->>DB: relê permissões
        P-->>U: menu e botões redesenhados se mudaram
    end
```

## 9.5 Cancelar nota de entrada confirmada (UC204)

```mermaid
sequenceDiagram
    actor U as Financeiro
    participant N as NotaEntradaRepository
    participant C as ContaPagarRepository
    participant E as MovimentoEstoqueRepository
    participant DB as PostgreSQL

    U->>N: CancelarAsync(chave, motivo)
    N->>DB: trava a nota (FOR UPDATE)
    N->>C: CancelarContasDaNotaAsync
    C->>DB: SELECT situações das parcelas FOR UPDATE
    alt alguma parcela paga
        C-->>U: "Há contas a pagar já baixadas para esta nota..."
    end
    C->>DB: UPDATE contas_pagar SET CANCELADA
    N->>E: RemoverEntradaAsync
    E->>DB: existe movimento posterior do produto?
    alt sim
        E-->>U: "Não é possível desfazer o estoque do produto X..."
    end
    E->>DB: volta saldo e custo médio aos valores "anteriores"
    E->>DB: DELETE movimentos da nota
    N->>DB: UPDATE notas_entrada SET CANCELADA, motivo
```

## 9.6 Recuperar a senha por e-mail (UC406)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant E as Esqueceu a senha (SSR)
    participant S as RecuperacaoSenhaService
    participant RR as RecuperacaoSenhaRepository
    participant M as SMTP
    participant R as Redefinir senha (SSR)
    participant DB as PostgreSQL

    U->>E: e-mail
    E->>S: SolicitarAsync(e-mail, IP)
    S->>S: limite por IP (10 por hora)
    S->>RR: SolicitarAsync
    RR->>DB: usuário ativo com esse e-mail
    opt usuário encontrado (transação em nome dele)
        RR->>DB: SELECT usuario FOR UPDATE e conta os pedidos da última hora
        RR->>DB: INSERT recuperacao_senha (hash do token, expira em 30 min)
    end
    S--)M: e-mail com /redefinirsenha?token=... (segundo plano)
    E-->>U: mensagem genérica (sempre a mesma)
    U->>R: abre o link, nova senha + confirmação
    R->>RR: RedefinirAsync(token, senha)
    RR->>DB: SELECT token + usuário ativo FOR UPDATE
    alt inválido, expirado ou usado
        RR-->>R: erro com a mensagem
    else válido
        RR->>DB: set_config(app.current_user_id = dono do token)
        RR->>DB: UPDATE usuarios SET senha (BCrypt)
        RR->>DB: marca usado e invalida os outros pendentes
        RR->>DB: INSERT historico_permissoes (SENHA)
        R-->>U: volta ao login, "Senha alterada com sucesso!"
    end
```
