namespace SistemaKaneko.Models
{
    public class CategoriasProduto
    {
        public int IdCategoriaProduto { get; set; }
        public string CategoriaProduto { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
