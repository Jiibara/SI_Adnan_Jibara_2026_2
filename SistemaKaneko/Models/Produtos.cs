namespace SistemaKaneko.Models
{
    public class Produtos
    {
        public int IdProduto { get; set; }
        public string Produto { get; set; } = "";
        public string Unidade { get; set; } = "";
        public int IdMarca { get; set; }
        public int IdCategoriaProduto { get; set; }
        public decimal PrecoCompra { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal Saldo { get; set; }
        public decimal CustoMedio { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public CategoriasProduto? CategoriasProduto { get; set; }
        public Marcas? Marca { get; set; }
    }
}
