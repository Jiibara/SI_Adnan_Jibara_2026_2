
namespace SistemaKaneko.Models
{
    public class Compras
    {
        public int NumeroCompra { get; set; }
        public int IdFornecedor { get; set; }
        public DateTime DataCompra { get; set; }
        public DateTime? DataPrevisaoEntrega { get; set; }
        public int? IdCondicaoPagamento { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal OutrasDespesas { get; set; }
        public decimal ValorTotal { get; set; }
        public string? Observacoes { get; set; }
        public string Situacao { get; set; } = "ABERTA";
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public List<ProdutosCompras> Produtos { get; set; } = [];
        public Fornecedores? Fornecedor { get; set; }
        public CondicaoPagamentos? Condicao { get; set; }
    }
}
