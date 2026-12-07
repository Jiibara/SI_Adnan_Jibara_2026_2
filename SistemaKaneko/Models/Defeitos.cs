namespace SistemaKaneko.Models
{
    public class Defeitos
    {
        public int IdDefeito { get; set; }
        public string Defeito { get; set; } = "";
        public int IdTipoDefeito { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public TiposDefeito? TiposDefeito { get; set; }

    }
}
