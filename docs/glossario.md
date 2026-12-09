# Glossário

Termos usados nas telas, nos casos de uso e no código do KERP, com o sentido que têm **neste sistema**.
"Evitar" lista as palavras que não se usam no lugar do termo, para que tela, documentação e código digam a
mesma coisa. As decisões por trás de algumas regras estão em [`adr/`](adr/).

## Ordem de serviço

**OS (Ordem de Serviço)**:
Atendimento de um aparelho de um cliente, da entrada no balcão até a entrega.
_Evitar_: chamado, pedido.

**Abertura**:
Tela do balcão em que o atendente registra cliente, aparelho, defeitos relatados e acessórios.

**Parte Técnica (OS Técnica)**:
Tela da bancada em que o técnico registra serviços, peças, equipamento, checklist e situação.

**Aparelho**:
O tipo do item atendido (ex.: COMPUTADOR, NOTEBOOK). O modelo e a série ficam na própria OS.

**Equipamento**:
A configuração do aparelho atendido: os componentes que ele tem (ex.: Ryzen 5 5500, 16 GB RAM, SSD 1 TB),
escolhidos pela pesquisa de produto. Não são peças vendidas nem movimentam estoque.
_Evitar_: peça, acessório.

**Acessório**:
O que o cliente deixou junto com o aparelho (ex.: carregador, cabo). Texto livre na Abertura.

**Situação da OS**:
Etapa em que a OS está (ABERTA, AGUARDANDO PEÇA, FECHADA...), cadastrada pelo dono. O efeito de cada situação
vem do **nome** ([ADR 0001](adr/0001-os-fechada-pelo-nome-da-situacao.md)).

**OS fechada**:
OS cuja situação tem no nome "fechad", "entreg", "finaliz" ou "conclu". Não pode mais ser alterada.
_Evitar_: encerrada, concluída (como estado do sistema).

**OS cancelada**:
OS cuja situação tem "cancel" no nome. Também está fechada, mas não pode ser faturada.

**Faturar a OS**:
Gerar a nota de saída (peças aprovadas) ou a nota de serviço (serviços) a partir de uma OS fechada e não
cancelada. Cada OS tem no máximo uma nota ativa de cada tipo.

**Defeito / Tipo de defeito**:
O problema relatado (ex.: "não liga") e o grupo a que ele pertence (ex.: energia).

**Procedimento sugerido**:
Procedimento ligado a um defeito, que entra sozinho no checklist ao abrir a OS
([ADR 0002](adr/0002-procedimentos-sugeridos-por-defeito.md)).

**Checklist**:
Os procedimentos da OS, que o técnico marca conforme executa.

**Peça aprovada**:
Peça da OS que o cliente aprovou. Só ela entra na nota de saída.

**Atendente / Técnico**:
O funcionário que abriu a OS / o usuário que executou cada serviço.

## Fiscal

**Nota de entrada**:
Nota do fornecedor. Ao ser confirmada, dá entrada no estoque e gera as contas a pagar.

**Nota de saída**:
Nota de venda de produtos. Ao ser confirmada, baixa o estoque e gera as contas a receber.

**Nota de serviço**:
Nota dos serviços prestados. Não mexe no estoque; gera contas a receber.
_Evitar_: "nota" sozinho quando o tipo importa.

**Situação da nota**:
PENDENTE (rascunho, pode ser editada ou excluída), CONFERIDA (confirmada: já movimentou estoque e contas) ou
CANCELADA (desfaz o que a nota fez).

**Confirmar a nota**:
Passar a nota de PENDENTE para CONFERIDA.
_Evitar_: fechar, finalizar, conferir (como ação).

**Rateio**:
Divisão do frete, do seguro e das outras despesas entre os itens da nota, proporcional ao valor de cada item.

**Custo final**:
Custo unitário do item depois do rateio e do desconto: (valor do item + rateios − desconto) ÷ quantidade.

## Compras e estoque

**Pedido de compra**:
O que foi pedido ao fornecedor, antes de a nota chegar (módulo "Compras"). Pode ser importado na nota de
entrada do mesmo fornecedor.
_Evitar_: "compra" no sentido de nota de entrada.

**Saldo**:
Quantidade do produto em estoque.

**Custo médio**:
Custo ponderado do estoque do produto, recalculado a cada entrada.

**Movimento de estoque**:
Cada entrada ou saída de estoque, com saldo e custo médio antes e depois. Só os movimentos alteram saldo e custo
médio ([ADR 0004](adr/0004-estoque-so-pelos-movimentos.md)).

## Financeiro

**Conta a pagar / Conta a receber**:
Uma parcela gerada pela confirmação de uma nota de entrada / de saída ou de serviço.
_Evitar_: título, boleto, duplicata.

**Conta avulsa**:
Conta a pagar lançada à mão, sem nota de entrada (aluguel, manutenção, serviços contratados).

**Parcela**:
Cada pagamento previsto de uma conta, numerado n/total.

**Condição de pagamento**:
Como o valor se divide: número de parcelas, percentual e dias de cada uma, juros, multa e desconto.
_Evitar_: forma de pagamento (são coisas diferentes).

**Forma de pagamento**:
O meio usado para pagar: dinheiro, PIX, cartão...

**Pagar / Receber**:
Registrar o pagamento de uma parcela, com data, forma e, se houver, desconto, juros e multa. A conta a pagar
fica PAGA; a conta a receber fica RECEBIDO.
_Evitar_: baixar, quitar.

**Arredondamento comercial**:
Meio centavo arredonda para cima (0,005 → 0,01). Ao dividir em parcelas, cada parcela é arredondada para baixo
e a última fecha o total ([ADR 0003](adr/0003-divisao-em-parcelas.md)).

## Cadastros

**Cliente / Fornecedor / Transportador**:
As partes com documento (CPF ou CNPJ), endereço e vários telefones e e-mails.

**Contato principal**:
O telefone ou e-mail marcado como principal; é o que aparece nas listas, nas pesquisas e no cabeçalho da OS.

**Funcionário**:
Pessoa da empresa, com função; tem um só e-mail porque ele pode estar ligado ao login de um usuário.

**Inativo**:
Registro que continua cadastrado mas não aparece para escolha. Usuários nunca são excluídos, só inativados.

## Acesso

**Usuário**:
Quem entra no sistema (login e senha). Pode estar ligado a um funcionário.

**Módulo**:
Uma tela do sistema, para fins de permissão.

**Permissão**:
O que o usuário pode fazer em cada módulo: Pesquisar (abrir a tela), Incluir ("+ Novo"), Editar (salvar,
confirmar notas, pagar e receber contas), Deletar (Excluir) e Cancelar (cancelar notas e contas avulsas).

**Perfil**:
Modelo pronto para preencher as permissões de um usuário (Administrador, Atendente, Técnico, Financeiro, Somente
consulta). Não fica gravado: o que vale é a matriz do usuário.

**Auditoria**:
Registro de quem e quando alterou cada linha, gravado pelo próprio banco em todas as tabelas.

## Listas

**Período da lista**:
Corte por data nas listas que crescem sempre (notas, contas, OS): 90 dias por padrão, ajustável na tela. O que
está em aberto aparece sempre ([ADR 0006](adr/0006-listas-por-periodo.md)).

**Página da lista**:
As mesmas listas mostram 50 linhas por vez, com "anterior/próxima"; a pesquisa e o total são feitos no banco
([ADR 0009](adr/0009-paginacao-no-servidor.md)).

**Em aberto**:
Nota ou conta PENDENTE, ou OS ainda não fechada.
