namespace SistemaKaneko.Models
{
    public class PermissoesUsuario
    {
        public int IdUsuario { get; set; }
        public int IdModulo { get; set; }
        public bool PodePesquisar { get; set; }
        public bool PodeIncluir { get; set; }
        public bool PodeEditar { get; set; }
        public bool PodeDeletar { get; set; }
        public bool PodeCancelar { get; set; }
        public Usuarios? Usuario { get; set; }
        public Modulos? Modulo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
    }
}
