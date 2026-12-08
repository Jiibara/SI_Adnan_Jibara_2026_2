namespace SistemaKaneko.Models
{
    public class TiposDefeito
    {
        public int IdTipoDefeito { get; set; }
        public string TipoDefeito { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
