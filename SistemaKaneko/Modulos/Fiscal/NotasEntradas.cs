namespace SistemaKaneko.Models
{
    public class NotasEntradas
    {
        public string Numero { get; set; } = "";
        public string Serie { get; set; } = "";
        public string Modelo { get; set; } = "";
        public int IdFornecedor { get; set; }
        public DateTime DataEmissao { get; set; }
        public DateTime? DataChegada { get; set; }
        public string TipoFrete { get; set; } = string.Empty;
        public decimal ValorProdutos { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal OutrasDespesas { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorTotal { get; set; }
        public int? IdCondicaoPagamento { get; set; }
        public int? IdTransportador { get; set; }
        public string? PlacaVeiculo { get; set; }
        public string? Observacoes { get; set; }
        public string Situacao { get; set; } = "PENDENTE";

        public int NumeroCompra {  get; set; }

        public string? MotivoCancelamento { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }

        public Fornecedores? Fornecedor { get; set; }
        public CondicaoPagamentos? CondicaoPagamento { get; set; }
        public Transportadores? Transportador { get; set; }
        public List<ProdutosNotaEntrada> Produtos { get; set; } = [];
    }
}
