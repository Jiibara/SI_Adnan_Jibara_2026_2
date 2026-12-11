namespace SistemaKaneko.Models
{
    public class HistoricoPermissoes
    {
        public int IdHistorico { get; set; }
        public int IdUsuario { get; set; }
        public string Acao { get; set; } = "";
        public string Alteracoes { get; set; } = "";
        public string? PermissoesAntes { get; set; }
        public string? PermissoesDepois { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }

        // Login de quem fez a alteração (id_usuario_ultima_alteracao).
        public string? Autor { get; set; }
    }
}
