namespace SistemaKaneko.Models
{
    public class SituacoesOS
    {
        public int IdSituacaoOs { get; set; }
        public string SituacaoOs { get; set; } = "";
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
