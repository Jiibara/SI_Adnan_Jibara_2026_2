namespace SistemaKaneko.Models;

// E-mails e telefones de clientes, fornecedores e transportadores (scripts/contatos.sql).
public class EmailContato
{
    public int Sequencia { get; set; }
    public string Email { get; set; } = "";
    public string Tipo { get; set; } = "COMERCIAL";
    public string? Contato { get; set; }
    public bool Principal { get; set; }

    public EmailContato Copia() => (EmailContato)MemberwiseClone();
}

public class TelefoneContato
{
    public int Sequencia { get; set; }
    public string Fone { get; set; } = "";
    public string Tipo { get; set; } = "COMERCIAL";
    public string? Contato { get; set; }
    public bool Principal { get; set; }

    public TelefoneContato Copia() => (TelefoneContato)MemberwiseClone();
}
