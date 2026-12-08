namespace SistemaKaneko.Models
{
    public class Modelos
    {
        public int IdModelo { get; set; }
        public string Modelo { get; set; } = "";  
        public int IdMarca { get; set; }
        public bool? Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Marcas? Marca { get; set; }

    }
}
