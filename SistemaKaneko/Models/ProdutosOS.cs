namespace SistemaKaneko.Models
{
    public class ProdutosOS
    {
        public int NumeroOs { get; set; }
        public int IdProduto { get; set; }
        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal DescontoPercentual { get; set; }
        public decimal DescontoValor { get; set; }
        public string Aprovado { get; set; } = "";
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Produtos? Produto { get; set; }
        public OrdemServicos? OrdemServico { get; set; }
    }
}
