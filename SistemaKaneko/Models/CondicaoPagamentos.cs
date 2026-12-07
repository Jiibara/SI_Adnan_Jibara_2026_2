namespace SistemaKaneko.Models
{
    public class CondicaoPagamentos
    {
        public int IdCondicaoPagamento { get; set; }
        public string CondicaoPagamento { get; set; } = "";
        public int NumeroParcela { get; set; }
        public decimal PercentualJuro { get; set; }
        public decimal PercentualMulta { get; set; }
        public decimal PercentualDesconto { get; set; }
        public bool? Ativo { get; set; }
        public List<Parcelas>? Parcelas { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
