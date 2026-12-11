namespace SistemaKaneko.Models
{
    public class OrdemServicos
    {
        public int NumeroOs { get; set; }
        public DateOnly DataAtendimento { get; set; }
        public DateOnly DataInicioServico { get; set; }
        public string Solicitante { get; set; } = "";
        public string Acessorio { get; set; } = "";
        public string Anotacao { get; set; } = "";
        public string Observacao { get; set; } = "";
        public string EntreguePara { get; set; } = "";
        public DateTime DataHoraFim { get; set; }
        //public string Posicao { get; set; } = "";
        //public bool Checagem { get; set; }
        public string Serie { get; set; } = "";
        public string ModeloAparelho { get; set; } = "";
        public bool TemGaratntia { get; set; }
        public string? NotaOriginal { get; set; }
        public string Voltagem { get; set; } = "";
        public string SistemaOperacional { get; set; } = "";
        public string VersaoOffice { get; set; } = "";
        public bool OfficeAtivo { get; set; }
        public string Bios { get; set; } = "";
        public bool TemLacres { get; set; }
        public bool EquipamentoLiga { get; set; }
        public string Senha { get; set; } = "";
        public int IdCliente { get; set; }
        public int IdFuncionario { get; set; }
        public int IdAparelho { get; set; }
        public int IdSituacaoOS { get; set; }
        public string TipoOs { get; set; } = "";
        public decimal Valor { get; set;  }
        public bool Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime DataUltimaAlteracao { get; set; }
        public int? IdUsuarioUltimaAlteracao { get; set; }
        public Clientes? Cliente { get; set; }
        public Funcionarios? Funcionario { get; set; }
        public Aparelhos? Aparelho { get; set; }
        public SituacoesOS? SituacaoOs { get; set; }
        public List<DefeitosOS> DefeitoOs { get; set; } = [];
        public List<ServicosOS> ServicoOs { get; set; } = [];
        public List<ProdutosOS> ProdutoOs { get; set; } = [];
        public List<EquipamentosOS> EquipamentoOs { get; set; } = [];
        public List<ProcedimentosOS> ProcedimentosOs { get; set; } = [];

    }
}
