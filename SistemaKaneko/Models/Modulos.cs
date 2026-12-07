namespace SistemaKaneko.Models
{
    public class Modulos
    {
        public int IdModulo { get; set; }
        public string Modulo { get; set; } = "";
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
