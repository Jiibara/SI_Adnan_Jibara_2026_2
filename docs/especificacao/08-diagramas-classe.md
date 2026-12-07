# 08 — Diagramas de Classe

## 8.1 Camadas da aplicação

O KERP é uma aplicação **Blazor Web App (.NET 8, Interactive Server)**: as telas rodam no servidor e conversam com
o navegador por uma conexão em tempo real. O acesso ao banco é feito com **Npgsql** e SQL escrito à mão (sem ORM).

```mermaid
classDiagram
    direction LR
    class Pagina {
        <<Razor component>>
        EstadosPagina, NotasEntradaPagina, ...
    }
    class Repositorio {
        <<Repository>>
        ListarAsync()
        ObterAsync(id)
        InserirAsync(model)
        AtualizarAsync(model)
        ExcluirAsync(id)
    }
    class Banco {
        TransacaoAsync(acao)
        UsuarioAtualAsync()
    }
    class NpgsqlDataSource
    class PostgreSQL {
        <<banco>>
        tabelas + triggers de auditoria
    }
    class PermissoesService {
        CarregarAsync(usuario)
        Pode(modulo, acao) bool
        Alteradas event
    }
    Pagina --> Repositorio : chama
    Pagina --> PermissoesService : Pode / SemPermissao
    Repositorio --> NpgsqlDataSource : leituras
    Repositorio --> Banco : gravações
    Banco --> NpgsqlDataSource
    Banco ..> PostgreSQL : set_config(app.current_user_id)
    NpgsqlDataSource --> PostgreSQL
```

- **Leituras** usam o `NpgsqlDataSource` direto.
- **Gravações** passam por `Banco.TransacaoAsync`, que abre a transação e informa ao banco o usuário logado; o
  trigger de auditoria usa esse valor.
- **Operações compostas** (confirmar nota) chamam métodos estáticos de outros repositórios dentro da mesma
  transação.

## 8.2 Base das telas e segurança

```mermaid
classDiagram
    class ComponentBase {
        <<Blazor>>
    }
    class PaginaBase {
        #MostrarToast(msg, sucesso)
        #Pode(modulo, acao) bool
        #SemPermissao(modulo, acao) bool
        #AoAlterarPermissoesAsync()
    }
    class FormularioBase {
        #MarcarComoOriginal(chave)
        #FecharComConfirmacao(chave, fechar)
    }
    class LookupBase
    class ModuloAttribute {
        +Modulo string
    }
    class ModuloPolicyProvider {
        GetPolicyAsync(nome)
    }
    class ModuloHandler {
        HandleRequirementAsync()
    }
    class PermissoesService {
        CarregarAsync(user)
        RecarregarAsync()
        IniciarAtualizacaoPeriodica()
        Pode(modulo, acao) bool
    }
    class ModulosSistema {
        <<static>>
        Todos : ModuloInfo[]
    }
    class PerfisPermissao {
        <<static>>
        Lista : PerfilPermissao[]
    }
    class Acao {
        <<enum>>
        Pesquisar
        Incluir
        Editar
        Deletar
        Cancelar
    }
    ComponentBase <|-- PaginaBase
    PaginaBase <|-- FormularioBase
    FormularioBase <|-- LookupBase
    PaginaBase --> PermissoesService
    ModuloPolicyProvider ..> ModuloAttribute : cria a política do módulo
    ModuloHandler --> PermissoesService
    PermissoesService ..> ModulosSistema
    PerfisPermissao ..> ModulosSistema
    PermissoesService ..> Acao
```

## 8.3 Domínio — documentos fiscais, estoque e financeiro

```mermaid
classDiagram
    class Produtos {
        int IdProduto
        string Produto
        decimal Saldo
        decimal CustoMedio
        decimal PrecoVenda
    }
    class NotasEntradas {
        string Numero
        string Modelo
        string Serie
        int IdFornecedor
        decimal ValorFrete
        decimal ValorTotal
        string Situacao
        List~ProdutosNotaEntrada~ Produtos
    }
    class ProdutosNotaEntrada {
        int IdProduto
        int Quantidade
        decimal ValorUnitario
        decimal RateioFrete
        decimal CustoFinal
    }
    class NotasSaidas {
        string Numero
        string TipoNota
        int? NumeroOs
        decimal ValorTotal
        string Situacao
        bool EhServico
    }
    class ProdutosNotaSaida
    class ServicosNotaSaida
    class MovimentosEstoque {
        string Tipo
        decimal Quantidade
        decimal SaldoAnterior
        decimal SaldoPosterior
        decimal CustoMedioAnterior
        decimal CustoMedioPosterior
    }
    class CondicaoPagamentos {
        string CondicaoPagamento
        decimal PercentualJuro
        decimal PercentualMulta
        decimal PercentualDesconto
    }
    class Parcelas {
        int NumeroParcela
        decimal Percentual
        int Dias
    }
    class ContasPagar {
        int NumeroParcela
        decimal ValorOriginal
        DateTime DataVencimento
        string Situacao
    }
    class ContasReceber
    class ContasPagarAvulsa

    NotasEntradas "1" *-- "1..*" ProdutosNotaEntrada
    NotasSaidas "1" *-- "0..*" ProdutosNotaSaida
    NotasSaidas "1" *-- "0..*" ServicosNotaSaida
    ProdutosNotaEntrada --> Produtos
    ProdutosNotaSaida --> Produtos
    NotasEntradas --> CondicaoPagamentos
    NotasSaidas --> CondicaoPagamentos
    CondicaoPagamentos "1" *-- "1..*" Parcelas
    NotasEntradas "1" --> "0..*" ContasPagar : gera ao confirmar
    NotasSaidas "1" --> "0..*" ContasReceber : gera ao confirmar
    NotasEntradas "1" --> "0..*" MovimentosEstoque : entrada
    NotasSaidas "1" --> "0..*" MovimentosEstoque : saída
    MovimentosEstoque --> Produtos
    ContasPagarAvulsa --> CondicaoPagamentos
```

## 8.4 Domínio — ordem de serviço

```mermaid
classDiagram
    class OrdemServicos {
        int NumeroOs
        DateOnly DataAtendimento
        string Solicitante
        string ModeloAparelho
        decimal Valor
        int IdSituacaoOS
    }
    class SituacoesOS {
        string SituacaoOs
    }
    class Clientes
    class Aparelhos
    class Funcionarios
    class DefeitosOS
    class ServicosOS {
        int Quantidade
        decimal VlrUnit
        string Tecnico
    }
    class ProdutosOS {
        int Quantidade
        decimal VlrUnit
        string Aprovado
    }
    class ProcedimentosOS
    class EquipamentosOS
    class NotasSaidas

    OrdemServicos --> Clientes
    OrdemServicos --> Aparelhos
    OrdemServicos --> Funcionarios : atendente
    OrdemServicos --> SituacoesOS
    OrdemServicos "1" *-- "0..*" DefeitosOS
    OrdemServicos "1" *-- "0..*" ServicosOS
    OrdemServicos "1" *-- "0..*" ProdutosOS
    OrdemServicos "1" *-- "0..*" ProcedimentosOS
    OrdemServicos "1" *-- "0..*" EquipamentosOS
    OrdemServicos "1" --> "0..2" NotasSaidas : uma de serviço e uma de saída ativas
```

## 8.5 Repositórios principais

| Repositório | Responsabilidade |
|---|---|
| `NotaEntradaRepository` | CRUD da nota de entrada; `ConfirmarAsync` e `CancelarAsync` (transação com estoque e contas a pagar). |
| `NotaSaidaRepository` | Notas de saída e de serviço; numeração; validação da OS de origem; confirmar e cancelar. |
| `MovimentoEstoqueRepository` | Único que altera `saldo` e `custo_medio`; registra e desfaz movimentos. |
| `ContaPagarRepository` / `ContasReceberRepository` | Geram as parcelas a partir da condição; pagar/receber; cancelar as contas de uma nota. |
| `ContaPagarAvulsaRepository` | Contas sem nota: criar parcelas, pagar com juros/multa/desconto, cancelar. |
| `OrdemServicoRepository` | Abertura e parte técnica; regras de OS fechada; OS faturáveis e em andamento. |
| `UsuariosRepository` / `PermissoesRepository` | Login, usuários, senhas, permissões e histórico. |
| `PainelRepository` | Consultas somente leitura da tela inicial. |
