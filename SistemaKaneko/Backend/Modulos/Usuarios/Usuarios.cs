namespace SistemaKaneko.Models
{
    public class Usuarios
    {
        public int IdUsuario { get; set; }
        public string Usuario { get; set; } = "";
        public string Email { get; set; } = "";
        public string Senha { get; set; } = "";
        public bool? Ativo { get; set; }
        public int? IdFuncionario { get; set; }
        public Funcionarios? Funcionario { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
