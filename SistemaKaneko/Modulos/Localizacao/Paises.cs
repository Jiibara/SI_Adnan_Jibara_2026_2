namespace SistemaKaneko.Models
{
    public class Paises
    {
        public int IdPais { get; set; }
        public string Pais { get; set; } = "";
        public string? Sigla { get; set; }
        public string? Ddi { get; set; }
        public string? Moeda { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}