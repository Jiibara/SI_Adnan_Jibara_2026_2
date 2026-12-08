namespace SistemaKaneko.Models
{
    public class FuncoesFuncionario
    {
        public int IdFuncaoFuncionario { get; set; }
        public string FuncaoFuncionario { get; set; } = "";
        public decimal SalarioBase { get; set; }
        public string? TipoCnh { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
