namespace SistemaKaneko.Models
{
    public class Cidades
    {
        public int IdCidade { get; set; }
        public string Cidade { get; set; } = "";
        public string? DDD { get; set; }
        public int IdEstado { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Estados? Estado { get; set; }
    }
}
