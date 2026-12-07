namespace SistemaKaneko.Models;

public class Clientes
{
    public int IdCliente { get; set; }
    public string TipoPessoa { get; set; } = "PJ";
    public string Cliente { get; set; } = "";
    public string Apelido { get; set; } = "";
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

    public string? RgInscEst { get; set; }
    public string? CpfCnpj { get; set; }
    public DateOnly? DataNascimento { get; set; }
    public string? Sexo { get; set; }
    public int? IdCondicaoPagamento { get; set; }
    public int LimiteCredito { get; set; }
    public bool? Ativo { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAlteracao { get; set; }
    public int? IdUsuarioUltimaAlteracao { get; set; }
    public Cidades? Cidade { get; set; }
    public CondicaoPagamentos? Condicao { get; set; }
}