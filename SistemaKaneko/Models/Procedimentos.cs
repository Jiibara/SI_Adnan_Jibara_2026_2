namespace SistemaKaneko.Models
{
    public class Procedimentos
    {
        public int IdProcedimento { get; set; }
        public string Procedimento { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
