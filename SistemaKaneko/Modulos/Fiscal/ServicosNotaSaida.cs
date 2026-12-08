namespace SistemaKaneko.Models
{
    public class ServicosNotaSaida
    {
        public string Numero { get; set; } = "";
        public string Modelo { get; set; } = "";
        public string Serie { get; set; } = "";
        public int IdCliente { get; set; }
        public int IdServico { get; set; }
        public decimal Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal DescontoPercentual { get; set; }
        public decimal DescontoValor { get; set; }
        public decimal ValorTotal { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Servicos? Servico { get; set; }
    }
}
