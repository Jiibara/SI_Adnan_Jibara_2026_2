using System.ComponentModel.DataAnnotations;
using SistemaKaneko.Data;
using SistemaKaneko.Models;
using static SistemaKaneko.Utils.Documentos;

namespace SistemaKaneko.Components;

// Campos comuns dos formulários de pessoas (clientes, fornecedores, transportadores e funcionários):
// tipo de pessoa, CPF/CNPJ, RG/inscrição estadual e endereço, com máscaras e validações.
// Na tela: <DocumentoCampos Form="form" /> e <EnderecoCampos Form="form" ... />.
// O formulário da página herda desta classe e só declara os campos próprios; se tiver validações
// próprias, sobrescreve Validate e devolve também as de base.Validate.
public abstract class FormPessoa : IValidatableObject
{
    // Sempre "PF" ou "PJ" (a página normaliza ao abrir o registro).
    public string TipoPessoa { get; set; } = "PJ";

    public bool EhPJ => TipoPessoa == "PJ";

    public string? CpfCnpj { get; set; }

    public string? RgInscEst { get; set; }

    // Tamanho da coluna rg_inscest da tabela do cadastro (13 em clientes/funcionários, 14 nos outros).
    public abstract int TamanhoRgInscEst { get; }

    [StringLength(50, ErrorMessage = "O logradouro aceita até 50 caracteres.")]
    public string? Logradouro { get; set; }

    [Range(0, 99999, ErrorMessage = "O número aceita até 5 dígitos.")]
    public int? Numero { get; set; }

    [StringLength(25, ErrorMessage = "O complemento aceita até 25 caracteres.")]
    public string? Complemento { get; set; }

    [StringLength(25, ErrorMessage = "O bairro aceita até 25 caracteres.")]
    public string? Bairro { get; set; }

    public string? Cep { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma cidade.")]
    public int IdCidade { get; set; }

    // Depois de preencher o formulário com o registro gravado: põe as máscaras nos documentos e no CEP.
    public void AplicarMascaras()
    {
        CpfCnpj = FormatarDocumento(CpfCnpj, TipoPessoa);
        if (!EhPJ) RgInscEst = FormatarRg(RgInscEst);
        Cep = FormatarCep(Cep);
    }

    public void AoMudarTipo()
    {
        CpfCnpj = FormatarDocumento(CpfCnpj, TipoPessoa);
        if (!EhPJ) RgInscEst = FormatarRg(RgInscEst);
    }

    public void AlterarDocumento(string? valor) =>
        CpfCnpj = FormatarDocumento(valor, TipoPessoa);

    // RG com máscara; inscrição estadual fica como digitada (o formato muda por estado).
    public void AlterarRg(string? valor) =>
        RgInscEst = EhPJ ? valor?.Trim().ToUpperInvariant() : FormatarRg(valor);

    public void AlterarCep(string? valor) =>
        Cep = FormatarCep(valor);

    public string NomeDocumento => EhPJ ? "CNPJ" : "CPF";

    // Parte comum da "chave" usada para saber se o formulário foi alterado (FormularioBase).
    public string ChavePessoa() =>
        string.Join("|", TipoPessoa, CpfCnpj, RgInscEst, Logradouro, Numero, Complemento, Bairro, Cep, IdCidade);

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var doc = Digitos(CpfCnpj);

        if (doc.Length > 0)
        {
            if (EhPJ && !CnpjValido(doc))
                yield return new ValidationResult("CNPJ inválido.", [nameof(CpfCnpj)]);

            if (!EhPJ && !CpfValido(doc))
                yield return new ValidationResult("CPF inválido.", [nameof(CpfCnpj)]);
        }

        if ((RgInscEst?.Length ?? 0) > TamanhoRgInscEst)
            yield return new ValidationResult($"Esse campo aceita até {TamanhoRgInscEst} caracteres.", [nameof(RgInscEst)]);

        var cep = Digitos(Cep);
        if (cep.Length > 0 && cep.Length != 8)
            yield return new ValidationResult("O CEP deve ter 8 dígitos.", [nameof(Cep)]);
    }
}

// Pessoa com vários e-mails e telefones (clientes, fornecedores e transportadores), editados no
// <ContatosEditor>. Funcionários têm um e-mail só e herdam direto de FormPessoa.
public abstract class FormPessoaComContatos : FormPessoa
{
    public List<EmailContato> Emails { get; set; } = [];

    public List<TelefoneContato> Telefones { get; set; } = [];

    // Carrega os contatos gravados; sem linhas nas tabelas de contatos (scripts/contatos.sql não rodado,
    // ou cadastro antigo) usa o fone/e-mail das colunas do cadastro. Abrir o formulário só depois disto:
    // salvar com as listas vazias apagaria os contatos.
    public async Task CarregarContatosAsync(ContatosRepository repo, CadastroContato cadastro, int id, string? fone, string? email)
    {
        var contatos = await repo.ListarAsync(cadastro, id);

        Emails = contatos?.Emails ?? [];
        Telefones = contatos?.Telefones ?? [];

        if (Telefones.Count == 0 && !string.IsNullOrWhiteSpace(fone))
            Telefones.Add(new TelefoneContato { Fone = fone, Principal = true });
        if (Emails.Count == 0 && !string.IsNullOrWhiteSpace(email))
            Emails.Add(new EmailContato { Email = email, Principal = true });

        foreach (var tel in Telefones)
            tel.Fone = FormatarFone(tel.Fone);
    }

    public string ChaveContatos() =>
        string.Join(";", Telefones.Select(t => $"{t.Fone},{t.Tipo},{t.Contato},{t.Principal}")) + "/" +
        string.Join(";", Emails.Select(e => $"{e.Email},{e.Tipo},{e.Contato},{e.Principal}"));

    // Cópias preparadas para gravar (só dígitos etc., sem mexer no que está na tela) e a primeira regra
    // violada, ou null. instalado = ContatosRepository.InstaladoAsync().
    public (List<EmailContato> Emails, List<TelefoneContato> Telefones, string? Erro) PrepararContatos(bool instalado)
    {
        var emails = Emails.Select(e => e.Copia()).ToList();
        var telefones = Telefones.Select(t => t.Copia()).ToList();
        ContatosRepository.Preparar(emails, telefones);

        var erro = ContatosRepository.Validar(emails, telefones,
            instalado ? ContatosRepository.TamanhoEmail : ContatosRepository.TamanhoEmailSemScript);

        return (emails, telefones, erro);
    }
}
