namespace SistemaKaneko.Models
{
    public class Nfes
    {
        public string Numero { get; set; } = "";
        public string Serie { get; set; } = "";
        public string Modelo { get; set; } = "";
        public int IdFornecedor { get; set; }
        public int? Pagina { get; set; }
        public string? NatOper { get; set; }
        public string? ProtAcesso { get; set; }
        public DateOnly? DataProtAcesso { get; set; }
        public TimeOnly? HoraProtAcesso { get; set; }
        public string? ChaveAcesso { get; set; }
        public DateOnly? DataEmit { get; set; }
        public DateOnly? DataEnt { get; set; }
        public TimeOnly? HoraEnt { get; set; }

        public decimal? BaseCalcIcms { get; set; }
        public decimal? ValorIcms { get; set; }
        public decimal? BaseCalcIcmsSub { get; set; }
        public decimal? ValorIcmsSub { get; set; }
        public decimal? ValorFrete { get; set; }
        public decimal? ValorSeguro { get; set; }
        public decimal? Desconto { get; set; }
        public decimal? OutrasDesp { get; set; }
        public decimal? ValorIpi { get; set; }

        public int? IdTransportador { get; set; }
        public string? FretePorConta { get; set; }
        public int? CodVeic { get; set; }
        public int? Quantidade { get; set; }
        public string? Especie { get; set; }
        public string? Marca { get; set; }
        public decimal? PesoBruto { get; set; }
        public decimal? PesoLiq { get; set; }
        public string? InfComp { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Fornecedores? Fornecedor { get; set; }
        public Transportadores? Transportador { get; set; }
        public Veiculos? Veiculo { get; set; }
        public List<ProdutosNfe> Itens { get; set; } = new();
    }
}
