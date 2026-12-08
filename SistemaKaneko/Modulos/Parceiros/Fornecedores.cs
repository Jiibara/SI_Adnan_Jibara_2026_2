namespace SistemaKaneko.Models;

public class Fornecedores
{
    public int IdFornecedor { get; set; }
    public string TipoPessoa { get; set; } = "PJ";
    public string? Fornecedor { get; set; }
    public string? NomeFantasia { get; set; }
    public string? Logradouro { get; set; }
    public int? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cep { get; set; }
    public int? IdCidade { get; set; }
    public string? Fone { get; set; }
    public string? Email { get; set; }

    // Todos os contatos (null = não carregados: gravar não mexe neles). Fone/Email acima = o principal.
    public List<EmailContato>? Emails { get; set; }
    public List<TelefoneContato>? Telefones { get; set; }

    public string? Site { get; set; }
    public string? RgInscEst { get; set; }
    public string? CpfCnpj { get; set; }
    public int? IdCondicaoPagamento { get; set; }
    public bool? Ativo { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAlteracao { get; set; }
    public int? IdUsuarioUltimaAlteracao { get; set; }
    public Cidades? Cidade { get; set; }
    public CondicaoPagamentos? Condicao { get; set; }
}