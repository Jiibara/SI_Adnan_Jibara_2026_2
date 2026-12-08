namespace SistemaKaneko.Models
{
    public class Funcionarios
    {
        public int IdFuncionario { get; set; }
        public string TipoPessoa { get; set; } = "PF";
        public string Funcionario { get; set; } = "";
        public string Apelido { get; set; } = "";
        public string? Logradouro { get; set; }
        public int? Numero { get; set; }
        public string? Complemento { get; set; }
        public string? Bairro { get; set; }
        public string? Cep { get; set; }
        public int IdCidade { get; set; }
        public string? Fone { get; set; }
        public string? Email { get; set; }
        public string? RgInscEst { get; set; }
        public string? CpfCnpj { get; set; }
        public string? TipoCnh { get; set; }
        public int NumeroCnh { get; set; }
        public DateOnly? ValidadeCnh { get; set; }
        public DateOnly? DataNascimento { get; set; }
        public string? Sexo { get; set; }
        public DateOnly? DataAdmissao { get; set; }
        public DateOnly? DataDemissao { get; set; }
        public decimal Salario { get; set; }
        public int IdFuncaoFuncionario { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Cidades? Cidade { get; set; }
        public FuncoesFuncionario? Funcao { get; set; }
    }
}
