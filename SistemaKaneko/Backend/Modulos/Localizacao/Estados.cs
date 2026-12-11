namespace SistemaKaneko.Models
{
    public class Estados
    {
        public int IdEstado { get; set; }
        public string Estado { get; set; } = "";
        public string? Uf { get; set; }
        public int IdPais { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Paises? Pais { get; set; }
    }
}
