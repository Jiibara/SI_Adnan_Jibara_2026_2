namespace SistemaKaneko.Models
{
    public class EquipamentosOS
    {
        public int NumeroOs { get; set; }
        public int IdProduto { get; set; }
        public int Quantidade { get; set; }
        public string? Observacao { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public OrdemServicos? OrdemServico { get; set; }
        public Produtos? Produto { get; set; }
    }
}
