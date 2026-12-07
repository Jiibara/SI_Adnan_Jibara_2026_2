namespace SistemaKaneko.Models
{
    public class Marcas
    {
        public int IdMarca { get; set; }
        public string Marca { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
