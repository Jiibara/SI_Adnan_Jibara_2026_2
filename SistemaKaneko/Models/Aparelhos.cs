namespace SistemaKaneko.Models
{
    public class Aparelhos
    {
        public int IdAparelho { get; set; }
        public string Aparelho { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
