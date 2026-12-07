namespace SistemaKaneko.Models
{
    public class FormasPagamento
    {
        public int IdFormaPagamento { get; set; }
        public string FormaPagamento { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
