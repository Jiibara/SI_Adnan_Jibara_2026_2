namespace SistemaKaneko.Models
{
    // Dados do painel da tela inicial (somente leitura, ver PainelRepository).

    // Origem de uma conta no painel.
    public static class OrigemContaPainel
    {
        public const string Pagar = "PAGAR";
        public const string Avulsa = "AVULSA";
        public const string Receber = "RECEBER";
    }

    // Contas em aberto de uma origem: vencidas e a vencer até a data limite.
    public record PainelResumoContas(string Origem, int VencidasQtd, decimal VencidasValor, int AVencerQtd, decimal AVencerValor);

    // Uma parcela em aberto (valor = saldo ainda não pago/recebido).
    public record PainelConta(string Origem, string Documento, string Nome, DateOnly Vencimento, decimal Valor);

    // Notas de saída confirmadas de um tipo (PRODUTO/SERVICO) no período.
    public record PainelFaturamento(string TipoNota, int Quantidade, decimal Valor);

    // Notas ainda pendentes (não confirmadas) por tipo: ENTRADA, PRODUTO, SERVICO.
    public record PainelNotasPendentes(int Entrada, int Produto, int Servico);
}
