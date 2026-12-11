namespace SistemaKaneko.Models
{
    public class ContasPagarAvulsa
    {
        public string NotaNumero { get; set; } = "";
        public string NotaModelo { get; set; } = "";
        public string NotaSerie { get; set; } = "";
        public int IdFornecedor { get; set; }
        public int NumeroParcela { get; set; }
        public int TotalParcelas { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal ValorPago { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorJuros { get; set; }
        public decimal ValorMulta { get; set; }
        public decimal PercentualJuros { get; set; }
        public decimal PercentualMulta { get; set; }
        public decimal PercentualDesconto { get; set; }
        public decimal ValorTotal { get; set; }
        public int? IdCondicaoPagamento { get; set; }
        public DateTime DataEmissao { get; set; }
        public DateTime DataVencimento { get; set; }
        public DateTime? DataPagamento { get; set; }
        public int? IdFormaPagamento { get; set; }
        public string Situacao { get; set; } = "PENDENTE";
        public string? Observacoes { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Fornecedores? Fornecedor { get; set; }
        public CondicaoPagamentos? CondicaoPagamento { get; set; }
    }
}
