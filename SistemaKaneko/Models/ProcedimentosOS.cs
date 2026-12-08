namespace SistemaKaneko.Models
{
    public class ProcedimentosOS
    {
        public int NumeroOS { get; set; }
        public int IdProcedimento { get; set; }
        public string? Tecnico { get; set; }
        public DateTime HoraFim { get; set; }
        public bool Checagem { get; set; }
        public string Posicao { get; set; } = "";
        public string Observacao { get; set; } = "";
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Procedimentos? Procedimentos { get; set; }
        public OrdemServicos? OrdemServico { get; set; }
    }
}
