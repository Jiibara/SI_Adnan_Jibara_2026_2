namespace SistemaKaneko.Models
{
    public class ProdutosCompras
    {
        public int NumeroCompra { get; set; }
        public int IdFornecedor { get; set; }
        public int IdProduto { get; set; }
        public decimal Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal DescontoPercentual { get; set; }
        public decimal DescontoValor { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal RateioFrete { get; set; }
        public decimal RateioSeguro { get; set; }
        public decimal RateioOutras { get; set; }
        public decimal CustoFinal { get; set; }
        public Produtos? Produto { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}