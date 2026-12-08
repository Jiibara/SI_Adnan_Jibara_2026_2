namespace SistemaKaneko.Models
{
    public class ServicosOS
    {
        public int NumeroOS { get; set; }
        public int IdServico { get; set; }
        public int Quantidade { get; set; }
        public decimal? ValorUnitario { get; set; }
        public decimal DescontoPercentual { get; set; }
        public decimal DescontoValor {  get; set; }
        public string? Tecnico { get; set; }
        public int IdFuncionario { get; set; }
        //public DateTime HoraFim { get; set; }
        //public bool Checagem { get; set; }
        //public string Posicao { get; set; } = "";
        //public string Observacao { get; set; } = "";
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Servicos? Servicos { get; set; }
        public Funcionarios? Funcionarios { get; set; }
        public OrdemServicos? OrdemServico { get; set; }
    }
}
