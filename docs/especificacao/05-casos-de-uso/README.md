# 05 — Casos de Uso

| Bloco | Arquivo | Casos de uso |
|---|---|---|
| 0xx | [Cadastros](cadastros.md) | UC001 Manter cadastro básico · UC002 Manter cliente e fornecedor · UC003 Manter produto · UC004 Manter condição de pagamento · UC005 Pesquisar e cadastrar pela consulta |
| 1xx | [Ordem de Serviço](ordem-servico.md) | UC101 Abrir OS · UC102 Registrar a parte técnica · UC103 Fechar ou cancelar a OS · UC104 Faturar a OS · UC105 Consultar e excluir OS |
| 2xx | [Compras e Fiscal](compras-fiscal.md) | UC201 Pedido de compra · UC202 Lançar nota de entrada · UC203 Confirmar nota de entrada · UC204 Cancelar nota de entrada · UC205 Nota de saída · UC206 Cancelar nota de saída/serviço · UC207 Nota de serviço |
| 3xx | [Financeiro](financeiro.md) | UC301 Pagar parcela · UC302 Receber parcela · UC303 Lançar conta avulsa · UC304 Pagar conta avulsa · UC305 Cancelar conta avulsa · UC306 Consultar o painel |
| 4xx | [Segurança](seguranca.md) | UC401 Entrar · UC402 Acessar tela e executar ação · UC403 Gerenciar usuários e permissões · UC404 Histórico · UC405 Alterar a própria senha · UC406 Recuperar a senha por e-mail |

## Diagrama geral

```mermaid
flowchart LR
    ATD([Atendente])
    TEC([Técnico])
    FIN([Financeiro])
    ADM([Administrador])

    ATD --- UC002[UC002 Manter cliente]
    ATD --- UC101[UC101 Abrir OS]
    TEC --- UC102[UC102 Parte técnica]
    TEC --- UC103[UC103 Fechar OS]
    FIN --- UC104[UC104 Faturar OS]
    FIN --- UC202[UC202/203 Nota de entrada]
    FIN --- UC205[UC205 Nota de saída]
    FIN --- UC301[UC301/302 Pagar e receber]
    FIN --- UC303[UC303 Conta avulsa]
    ADM --- UC403[UC403 Usuários e permissões]
    ADM --- UC404[UC404 Histórico]
    ATD --- UC401[UC401 Entrar]
    ATD --- UC406[UC406 Esqueceu a senha]
    TEC --- UC401
    FIN --- UC401
    ADM --- UC401
```

Todos os casos de uso exigem usuário autenticado (UC401) com a permissão correspondente no módulo da tela
(UC402). O administrador é qualquer usuário com permissão no módulo Usuários.

## Fluxo de exceção comum a todos os cadastros e documentos

| # | Situação | Mensagem |
|---|---|---|
| EC1 | Valor maior que o tamanho do campo no banco. | "Um dos campos informados excede o limite de caracteres permitido." (ou a mensagem específica da tela) |
| EC2 | Registro duplicado (índice único). | "Já existe um(a) [entidade] cadastrado(a) com esses dados." |
| EC3 | Exclusão de registro usado em outro cadastro ou documento. | "O(A) [entidade] \"[nome]\" está em uso e não pode ser excluído(a)." |
| EC4 | Usuário sem a permissão da ação. | "Você não tem permissão para [ação] em [tela]." |
| EC5 | Fechar o formulário com alterações não salvas. | Pergunta "Fechar sem salvar?" com as opções de continuar editando ou descartar. |
