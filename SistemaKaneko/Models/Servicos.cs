namespace SistemaKaneko.Models
{
    public class Servicos
    {
        public int IdServico { get; set; }
        public string Servico { get; set; } = "";
        public decimal Valor { get; set; }
        public int IdCategoriaServico { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public CategoriasServico? CategoriasServico { get; set; }
    }
}
