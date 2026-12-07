namespace SistemaKaneko.Models
{
    public class DefeitosOS
    {
        public int NumeroOs { get; set; }
        public int IdDefeito { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public OrdemServicos? OrdemServico { get; set; }
        public Defeitos? Defeito { get; set; }
    }
}
