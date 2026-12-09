# 05.2 — Ordem de Serviço (UC1xx)

A OS é feita em duas telas: a **Abertura** (balcão, atendente) e a **Parte Técnica** (bancada, técnico). A lista
"Ordens de Serviço" dá acesso às duas.

## UC101 — Abrir ordem de serviço

**Ator:** atendente (módulo Ordens de Serviço, ação "Incluir").

**Pré-condições:** cliente, aparelho e situações de OS cadastrados.

### Fluxo principal

1. O atendente clica em "+ Nova OS" na lista de Ordens de Serviço.
2. O sistema abre a Abertura com a data de hoje, a situação inicial (a primeira situação ativa cujo nome contém
   "aberta") e o atendente = funcionário vinculado ao usuário logado.
3. O atendente seleciona o cliente (o telefone é exibido), o aparelho, o modelo (sugestões da marca), o tipo de
   atendimento, a voltagem (obrigatória para fonte, monitor, impressora), os acessórios deixados, quem trouxe
   (solicitante), o relato do cliente e os defeitos relatados (vários). Abaixo dos defeitos, o sistema mostra
   "Procedimentos que entram automaticamente no checklist da OS: [lista]" (os procedimentos sugeridos dos
   defeitos, ver RN105).
4. Se for retorno em garantia, marca "garantia" e informa a nota original.
5. O atendente clica em "Abrir OS". O sistema grava a OS, os defeitos e os procedimentos sugeridos (RN105) e mostra
   "OS #[número] aberta com sucesso!" (com procedimentos: "OS #[número] aberta com sucesso! Procedimentos incluídos
   no checklist: [quantidade]."), com as opções "Abrir outra OS" e "Ir para a parte técnica".

### Regras de negócio

| RN | Regra |
|---|---|
| RN101 | Cliente, aparelho, atendente, situação e data de abertura são obrigatórios. |
| RN102 | A data de abertura não pode ser posterior à data de hoje. |
| RN103 | Atendimento em garantia exige o número da nota original. |
| RN104 | Abrir uma OS já gravada (pelo número) mostra os dados em modo consulta, sem permitir alteração nesta tela. |
| RN105 | Os procedimentos ativos ligados aos defeitos relatados (cadastro de Defeitos, UC001) entram no checklist da OS na mesma transação, uma vez cada, sem checagem e sem data de fim. Na parte técnica (UC102) o técnico pode removê-los ou acrescentar outros. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "Selecione o cliente." / "Selecione o aparelho." / "Selecione o atendente." / "Selecione a situação da OS." |
| E2 | "A data de abertura não pode ser posterior à data de hoje." |
| E3 | "Informe o número da NF original que gerou o retorno/garantia." |
| E4 | "Você não tem permissão para abrir ordens de serviço." (sem a ação "Incluir") |

---

## UC102 — Registrar a parte técnica

**Ator:** técnico (módulo OS Técnica, ação "Editar").

### Fluxo principal

1. O técnico abre "OS Técnica" e escolhe uma OS da lista (ou vem pelo botão "Parte Técnica" da lista de OS).
2. O sistema mostra o cabeçalho (cliente, telefone, aparelho, série, acessório, defeito relatado) e duas abas:
   - **Atendimento:** serviços executados (pesquisa de serviço, quantidade, valor, desconto, técnico), peças
     (pesquisa de produto, quantidade, valor, desconto, aprovação do cliente) e totais. Ao adicionar, o valor
     unitário vem do cadastro (valor do serviço, preço de venda do produto) e pode ser alterado;
   - **Equipamento e procedimentos:** processador, placa-mãe, memória, armazenamento (pesquisa de produto),
     sistema operacional, Office, BIOS, lacres, se liga, e os procedimentos executados.
3. O técnico atualiza a situação (ex.: EM ANDAMENTO, AGUARDANDO PEÇA, FECHADA) e salva.
4. O sistema grava a OS e substitui os itens na mesma transação.

### Regras de negócio

| RN | Regra |
|---|---|
| RN201 | Só peça com aprovação "APROVADO" entra na nota de saída (UC104). |
| RN202 | Um serviço ou produto não pode aparecer duas vezes na mesma OS. |
| RN203 | Valores e descontos não podem ser negativos; desconto percentual entre 0 e 100. |
| RN204 | A data de início do serviço não pode ser anterior à de atendimento; a de término, anterior à de início. |
| RN205 | Quem não tem "Editar" no módulo OS Técnica vê a OS apenas para consulta. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "Há um item repetido na lista (serviço ou produto)." |
| E2 | "O valor unitário não pode ser negativo." |
| E3 | "A data de início do serviço não pode ser anterior à data de atendimento." |
| E4 | "Há campos inválidos. Confira as duas abas." |

---

## UC103 — Fechar ou cancelar a OS

**Ator:** técnico ou atendente.

**Fluxo principal:** o usuário muda a situação da OS para uma situação de fechamento (ex.: FECHADA, ENTREGUE) ou de
cancelamento (CANCELADA) e salva. A partir daí a OS fica somente para consulta.

### Regras de negócio

| RN | Regra |
|---|---|
| RN301 | O efeito da situação vem do **nome**: contendo "fechad", "entreg", "finaliz" ou "conclu" → fechada; contendo "cancel" → cancelada (fechada e não faturável). Decisão do dono da empresa; ver [RG08](../02-analise-negocio.md#24-regras-gerais-do-negócio). |
| RN302 | Vale a situação **gravada**: a OS só trava depois de salva com a situação de fechamento. |
| RN303 | OS fechada ou cancelada não pode ser alterada — a checagem é feita dentro da transação, com a OS travada. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "OS fechada: não pode ser alterada." |

---

## UC104 — Faturar a OS

**Ator:** financeiro (módulos Notas de Serviço e/ou Notas de Saída, ação "Incluir").

**Pré-condições:** OS fechada e não cancelada, com serviços (para nota de serviço) ou peças aprovadas (para nota de
saída), e sem nota ativa daquele tipo.

### Fluxo principal

1. Em Notas de Serviço (ou Notas de Saída), o usuário clica em "+ Nova Nota" e, no campo OS, em "Pesquisar".
2. O sistema lista apenas as OS que ainda podem gerar nota daquele tipo, com cliente e valor dos itens.
3. O usuário escolhe a OS; o sistema preenche o cliente e os itens (serviços, ou peças aprovadas).
4. O usuário escolhe a condição de pagamento e segue o UC207 (serviço) ou UC205 (produto).

### Regras de negócio

| RN | Regra |
|---|---|
| RN401 | Só OS fechada e não cancelada gera nota. |
| RN402 | A nota precisa ser do mesmo cliente da OS. |
| RN403 | Cada OS tem no máximo **uma** nota de serviço e **uma** nota de saída que não estejam canceladas (índice único no banco). Cancelada a nota, a OS volta a poder ser faturada. |

### Exceções

| # | Mensagem |
|---|---|
| E1 | "A OS [n] está com situação [situação]. Só OS fechada pode gerar nota." |
| E2 | "A nota precisa ser do mesmo cliente da OS [n]." |
| E3 | "A OS [n] já tem a nota de serviço [número/série]." / "A OS [n] já tem a nota de saída [número/série]." |

---

## UC105 — Consultar e excluir OS

**Fluxo principal:** a lista de Ordens de Serviço mostra número, atendimento, cliente, aparelho, modelo, técnicos e
situação (com cor: aberta, fechada, cancelada), com pesquisa por qualquer coluna. Cada linha tem "Abertura OS"
(consulta), "Parte Técnica" (com permissão no módulo OS Técnica) e "Excluir" (com "Excluir").
A lista abre com as OS atendidas nos últimos 90 dias (seletor: 30 dias, 90 dias, 12 meses ou todo o período); as OS
ainda não fechadas aparecem sempre, qualquer que seja a data. A lista mostra 50 OS por página e a pesquisa procura
no banco.

**Regra:** uma OS que já tenha nota vinculada não pode ser excluída (a nota a referencia).
