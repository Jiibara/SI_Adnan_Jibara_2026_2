namespace SistemaKaneko.Models
{
    public class Parcelas
    {
        public int IdCondicaoPagamento { get; set; }
        public int NumeroParcela { get; set; }
        public decimal Percentual { get; set; }
        public int Dias { get; set; }
        public int IdFormaPagamento { get; set; }
        public CondicaoPagamentos? CondicaoPagamento { get; set; }
        public FormasPagamento? FormaPagamento { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
