namespace SistemaKaneko.Models
{
    public class CategoriasServico
    {
        public int IdCategoriaServico { get; set; }
        public string CategoriaServico { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
