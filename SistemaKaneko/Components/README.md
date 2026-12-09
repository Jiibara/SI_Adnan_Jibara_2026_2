# Componentes reutilizáveis — SistemaKaneko

Este pacote contém componentes Razor genéricos e uma folha de estilos extraída da página de Estados.

## Instalação

1. Copie `Components/*.razor` para a pasta `Components` do projeto.
2. Copie `wwwroot/css/cadastros.css` para a pasta correspondente do projeto.
3. Adicione a folha CSS ao documento principal do Blazor:
   - Blazor Web App: normalmente em `Components/App.razor`, dentro do `<head>`.
   - Blazor WebAssembly: normalmente em `wwwroot/index.html`.

```html
<link rel="stylesheet" href="css/cadastros.css" />
```

4. Nas páginas, adicione `@using SistemaKaneko.Components` se esse for o namespace configurado para os componentes.

## Exemplos

### Cabeçalho da página

```razor
<PageHeader Title="Estados"
            Label="CADASTROS"
            Description="Consulta e gerenciamento de estados">
    <Action>
        <button class="btn-primary" @onclick="AbrirNovo">+ Novo Estado</button>
    </Action>
</PageHeader>
```

### Pesquisa

```razor
<SearchBox @bind-Value="pesquisa"
           Placeholder="Pesquisar estado, UF ou país..." />
```

### Situação

```razor
<StatusBadge Ativo="@item.Ativo" />
```

### Botões de ação

```razor
<ActionButtons OnEdit="@(() => AbrirEdicao(item))"
               OnDelete="@(() => SolicitarExclusao(item))"
               PodeEditar="@Pode(ModulosSistema.Clientes, Acao.Editar)"
               PodeExcluir="@Pode(ModulosSistema.Clientes, Acao.Deletar)" />
```

### Permissões (PaginaBase)

```razor
@attribute [Modulo(ModulosSistema.Clientes)]   @* exige "pesquisar"; sem ela, Acesso negado *@

@if (Pode(ModulosSistema.Clientes, Acao.Incluir))
{
    <button type="button" class="btn-primary" @onclick="Novo">+ Novo Cliente</button>
}

@code {
    private async Task ExcluirAsync()
    {
        if (SemPermissao(ModulosSistema.Clientes, Acao.Deletar)) return;   // mostra o toast e sai
        ...
    }
}
```

### Campo de senha (mostrar/ocultar)

Use no lugar de `<InputText type="password">`: mostra um botão de olho que alterna entre senha visível e oculta.
Funciona por JavaScript (`wwwroot/js/campo-senha.js`), então vale também no login, que não é interativo.

```razor
<CampoSenha @bind-Value="form.Senha" autocomplete="new-password" />
```

### Campo numérico

Use no lugar de `<InputNumber>`: se a caixa ficar vazia, o valor vira 0 (em `int`, `decimal`...) em vez do aviso
"The ... field must be a number.". Em campo anulável (`int?`) vazio continua nulo. O tipo é deduzido do `@bind-Value`.

```razor
<InputNumero class="form-input" @bind-Value="form.ValorFrete" step="0.01" />
```

### Estado vazio

```razor
<EmptyState Title="Nenhum estado encontrado"
            Description="Cadastre um novo estado ou altere sua pesquisa." />
```

### Mensagem toast

```razor
<ToastMessage Message="@mensagem"
              IsError="@erro"
              OnClose="LimparMensagem" />
```

### Diálogo de confirmação

```razor
<ConfirmDialog Title="Excluir estado?"
               Message="Deseja realmente excluir este estado?"
               ConfirmText="Excluir"
               BusyText="Excluindo..."
               Danger="true"
               Busy="@excluindo"
               OnCancel="CancelarExclusao"
               OnConfirm="ExcluirAsync" />
```

### Modal genérico

```razor
<ModalShell Title="Novo registro" OnRequestClose="TentarFechar">
    <ChildContent>
        <!-- Campos específicos da página -->
    </ChildContent>
    <FooterContent>
        <button class="btn-secondary" @onclick="TentarFechar">Cancelar</button>
        <button class="btn-primary" @onclick="SalvarAsync">Salvar</button>
    </FooterContent>
</ModalShell>
```

## Importante

Os componentes substituem marcação visual repetida. As regras específicas de cada cadastro — validações, consultas, filtros e persistência — continuam na página ou em serviços/repositórios. O próximo passo é migrar cada página para usar esses componentes, removendo o HTML e CSS duplicados gradualmente.

## Componentes de tela (base e listagens)

### FormularioBase + ConfirmarDescarte ("fechar sem salvar")

```razor
@inherits FormularioBase
...
<ConfirmarDescarte Visivel="ConfirmandoDescarte" OnContinuar="ContinuarEditando" OnDescartar="DescartarAlteracoes" />

@code {
    private void Novo() { form = new(); MarcarComoOriginal(ChaveForm()); mostrandoForm = true; }
    private void TentarFechar() { if (salvando) return; FecharComConfirmacao(ChaveForm(), FecharModal); }
}
```

### TabelaCadastro (listagem das telas de cadastro)

```razor
<TabelaCadastro Itens="@Filtrados" @bind-Filtro="filtro" Placeholder="Pesquisar estado..."
                Carregando="@carregando" TextoCarregando="Carregando estados..."
                TituloVazio="Nenhum estado encontrado">
    <Cabecalho><tr><th>Estado</th><th>UF</th></tr></Cabecalho>
    <Linha Context="e"><tr @key="e.IdEstado"><td>@e.Estado</td><td>@e.Uf</td></tr></Linha>
    <Rodape><span>Total de estados: <strong>@(todos?.Count ?? 0)</strong></span></Rodape>
</TabelaCadastro>
```

`Filtros` (opcional) põe controles na barra, entre a pesquisa e o contador.

**Lista paginada no servidor** (notas, contas, OS; ADR 0009): a página guarda um `ListaPaginada<T>`
(`Components/ListaPaginada.cs`: consulta, página carregada, espera da digitação) e passa a página e o resultado;
o contador mostra o total e o `Paginador` aparece no rodapé.

```razor
<TabelaCadastro Itens="@lista.Itens" Filtro="@lista.Texto" FiltroChanged="PesquisarAsync"
                Paginado="lista.Resultado" OnPagina="IrParaPaginaAsync" Carregando="@lista.Carregando" ...>

@code {
    private readonly ListaPaginada<NotasEntradas> lista = new();
    private async Task PesquisarAsync(string t) { if (await lista.PesquisarAsync(t)) await CarregarAsync(); }
    private async Task IrParaPaginaAsync(int p) { lista.IrPara(p); await CarregarAsync(); }
    // CarregarAsync: try { await lista.CarregarAsync(Repo.ListarPaginaAsync); } catch { log + toast }
    public override void Dispose() { lista.Dispose(); base.Dispose(); }
}
```

O repositório monta a página com `Data/ListagemPaginada.ConsultarAsync` (SELECT da lista, condição com `@termo` e
`@desde`, ordem e, se o rodapé mostra valor, a soma).

### Paginador

"51–100 de 336" e botões « ‹ › » (some quando tudo cabe numa página). Já vem no rodapé do `TabelaCadastro` com
`Paginado`; telas de layout próprio usam direto: `<Paginador Resultado="lista.Resultado" OnPagina="IrParaPaginaAsync" />`.

### FiltroPeriodo (listas que crescem sempre: notas, contas, OS)

Seletor "Últimos 30 dias / 90 dias / 12 meses / Todo o período" (`Utils/Periodo`, padrão 90 dias). A tela guarda
os dias e recarrega a lista; o corte é feito **no banco** (`ConsultaPaginada.Desde`, via `ListaPaginada.AlterarPeriodo`), e o
que está em aberto (nota/conta PENDENTE, OS não fechada) aparece qualquer que seja a data.

```razor
<TabelaCadastro ...>
    <Filtros>
        <FiltroPeriodo Dias="lista.Periodo" DiasChanged="AlterarPeriodoAsync" Observacao="Pendentes aparecem sempre." />
    </Filtros>
    ...
</TabelaCadastro>

@code {
    private async Task AlterarPeriodoAsync(int? dias) { lista.AlterarPeriodo(dias); await CarregarAsync(); }
}
```

### LookupModal (consultas XxxLookup)

```razor
<LookupModal Titulo="Consulta de Marcas" Subtitulo="@Subtitulo" OnFechar="Fechar"
             @bind-Pesquisa="pesquisa" Itens="@Filtrados" Carregando="@carregando"
             TituloVazio="Nenhuma marca encontrada">
    <Acoes>@if (PermitirCadastro && Pode(ModulosSistema.Marcas, Acao.Incluir)) { <button class="btn-primary btn-small" @onclick="AbrirCadastro">+ Nova marca</button> }</Acoes>
    <Cabecalho><tr><th>Marca</th><th></th></tr></Cabecalho>
    <Linha Context="m"><tr @key="m.IdMarca"><td>@m.Marca</td><td>...Selecionar...</td></tr></Linha>
</LookupModal>
```

### CadastroEmbutido ("+ Novo" da consulta abre a tela de cadastro inteira)

A consulta não tem formulário próprio: renderiza a página de cadastro com `Embutido="true"`, que mostra só o
formulário completo de inclusão por cima da consulta e devolve o id gravado.

```razor
@if (cadastrando)
{
    <CadastroEmbutido>
        <MarcasPagina Embutido="true" OnCadastrado="CadastradoAsync" OnFechado="() => cadastrando = false" />
    </CadastroEmbutido>
}

@code {
    private async Task CadastradoAsync(int id)
    {
        cadastrando = false;
        await CarregarAsync();
        var nova = marcas.FirstOrDefault(m => m.IdMarca == id);
        await SelecionarCadastradoAsync(nova, nova?.Ativo, OnSelect);   // LookupBase
    }
}
```

Na página (FormularioBase): listagem dentro de `@if (!Embutido)`, `if (Embutido) Novo();` depois de carregar e,
logo após incluir, `if (cadastro && await CadastroConcluidoAsync(p.IdMarca)) return;`.

### CampoReferencia (base dos XxxField)

Mostra o nome de um registro a partir do id, buscando só esse registro (`ObterAsync`).


### ContatosEditor

Telefones e e-mails (vários, com tipo, contato e principal) de cliente, fornecedor e transportador. Altera as
listas recebidas; a gravação é do repositório do cadastro (`ContatosRepository.GravarAsync`, na mesma transação).

```razor
<ContatosEditor Emails="form.Emails"
                Telefones="form.Telefones"
                Multiplos="contatosInstalado"
                TamanhoEmail="@(contatosInstalado ? ContatosRepository.TamanhoEmail : ContatosRepository.TamanhoEmailSemScript)" />
```

Com `FormPessoaComContatos` (abaixo): `form.CarregarContatosAsync(...)` ao abrir e `form.PrepararContatos(contatosInstalado)`
ao salvar (cópias preparadas + a mensagem de erro para o toast). Sem `scripts/contatos.sql`, `Multiplos="false"` limita a um telefone e um e-mail.

### FormPessoa + DocumentoCampos + EnderecoCampos (cadastros de pessoas)

Clientes, fornecedores, transportadores e funcionários. O formulário da página herda de `FormPessoa`
(`Components/FormPessoa.cs`; com vários e-mails/telefones, de `FormPessoaComContatos`), que já tem tipo de
pessoa, CPF/CNPJ, RG/IE e endereço com as máscaras (`AlterarDocumento`, `AlterarRg`, `AlterarCep`,
`AoMudarTipo`, `AplicarMascaras`) e as validações (CPF/CNPJ, CEP, tamanho do RG/IE). A página declara só os
campos próprios e `TamanhoRgInscEst` (tamanho da coluna `rg_inscest`); validações extras sobrescrevem
`Validate` e devolvem também as de `base.Validate`.

```razor
<InputSelect class="form-input" @bind-Value="form.TipoPessoa" @bind-Value:after="form.AoMudarTipo"> ... </InputSelect>

<EnderecoCampos Form="form" OnPesquisarCidade="AbrirConsultaCidades" />

<div class="form-grid" style="--cols: minmax(200px, 1fr) minmax(200px, 1fr)">
    <DocumentoCampos Form="form" />   @* só os dois .field: cabe numa linha com outras colunas *@
</div>
```

Ao abrir um registro: preencher o formulário com os valores gravados e chamar `form.AplicarMascaras()`.
`ChaveForm()` da página começa com `form.ChavePessoa()` (e `form.ChaveContatos()`). A `CidadeLookup` continua
na página, fora do `EditForm` (o Enter da pesquisa enviaria o formulário).
