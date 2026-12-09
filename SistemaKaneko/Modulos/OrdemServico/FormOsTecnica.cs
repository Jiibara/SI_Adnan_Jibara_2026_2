using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Telas;

// Formulário da parte técnica da OS (OsTecnicaPagina e seus componentes OsTecnica*). Não é gravado como
// está: a página monta a OrdemServicos com ele ao salvar.
public class FormOsTecnica
{
    // Campos da aba Equipamento que absorvem linhas de equipamentos_os, pela categoria do produto.
    public const string SlotProcessador = "processador";
    public const string SlotPlacaMae = "placa-mae";
    public const string SlotMemoria = "memoria";
    public const string SlotArmazenamento = "armazenamento";

    public int NumeroOs { get; set; }
    public int IdSituacaoOs { get; set; }
    public bool TemGarantia { get; set; }

    [StringLength(150, ErrorMessage = "A observação aceita até 150 caracteres.")]
    public string? ObservacaoTecnico { get; set; }

    // Dados do equipamento
    [StringLength(10, ErrorMessage = "Aceita até 10 caracteres.")]
    public string? SistemaOperacional { get; set; }

    [StringLength(10, ErrorMessage = "Aceita até 10 caracteres.")]
    public string? VersaoOffice { get; set; }

    public bool OfficeAtivo { get; set; }

    [StringLength(30, ErrorMessage = "Aceita até 30 caracteres.")]
    public string? Senha { get; set; }

    public bool TemLacres { get; set; }
    public bool EquipamentoLiga { get; set; }

    [StringLength(15, ErrorMessage = "Aceita até 15 caracteres.")]
    public string? Bios { get; set; }

    public int IdProcessador { get; set; }
    public int IdPlacaMae { get; set; }
    public int IdMemoria { get; set; }

    // Gravados na observação (equipamentos_os.observacao, varchar 150) do componente.
    [StringLength(150, ErrorMessage = "Aceita até 150 caracteres.")]
    public string? Socket { get; set; }

    [StringLength(150, ErrorMessage = "Aceita até 150 caracteres.")]
    public string? MemoriaMax { get; set; }

    public List<FormOsArmazenamento> Armazenamentos { get; set; } = [];
    public List<FormOsProcedimento> Procedimentos { get; set; } = [];

    public List<FormOsServico> Servicos { get; set; } = [];
    public List<FormOsProduto> Produtos { get; set; } = [];
    public List<FormOsEquipamento> Equipamentos { get; set; } = [];

    // ───── Totais ─────

    public decimal TotalServicos => Servicos.Sum(s => s.Total);
    public decimal TotalPecas => Produtos.Sum(p => p.Total);
    public decimal Subtotal => Servicos.Sum(s => s.Bruto) + Produtos.Sum(p => p.Bruto);
    public decimal DescontoTotal => Servicos.Sum(s => s.DescontoTotal) + Produtos.Sum(p => p.DescontoTotal);

    // Retorno / Garantia não custa nada.
    public decimal TotalGeral => TemGarantia ? 0m : Subtotal - DescontoTotal;

    // ───── Componentes do equipamento (equipamentos_os) ─────

    // Campo da tela pelo nome da categoria do produto (mesmo critério do ProdutoLookup); null = nenhum.
    public static string? SlotDaCategoria(string? nomeCategoria)
    {
        if (string.IsNullOrWhiteSpace(nomeCategoria)) return null;

        var n = SemAcento(nomeCategoria);

        if (n.Contains("processador")) return SlotProcessador;
        if (n.Contains("placa mae") || n.Contains("placa-mae") || n.Contains("motherboard") || n.Contains("mainboard")) return SlotPlacaMae;
        if (n.Contains("memoria")) return SlotMemoria;
        if (n.Contains("hd") || n.Contains("ssd") || n.Contains("armazenamento") || n.Contains("disco") || n.Contains("storage")) return SlotArmazenamento;

        return null;
    }

    // Distribui as linhas de equipamentos_os nos campos da tela: o primeiro processador, placa-mãe e memória;
    // todos os HD/SSD. Socket fica na observação da placa-mãe, Máx. na da memória e Usado na de cada HD/SSD.
    // As demais linhas ficam sem campo e são preservadas ao salvar.
    public void PreencherComponentes(Func<int, string?> nomeDaCategoria)
    {
        foreach (var e in Equipamentos)
        {
            var slot = SlotDaCategoria(nomeDaCategoria(e.IdCategoriaProduto));

            switch (slot)
            {
                case SlotProcessador when IdProcessador == 0:
                    IdProcessador = e.IdProduto;
                    break;

                case SlotPlacaMae when IdPlacaMae == 0:
                    IdPlacaMae = e.IdProduto;
                    Socket = e.Observacao;
                    break;

                case SlotMemoria when IdMemoria == 0:
                    IdMemoria = e.IdProduto;
                    MemoriaMax = e.Observacao;
                    break;

                case SlotArmazenamento:
                    Armazenamentos.Add(new FormOsArmazenamento
                    {
                        IdProduto = e.IdProduto,
                        Nome = e.Nome,
                        Quantidade = e.Quantidade > 0 ? e.Quantidade : 1,
                        Usado = e.Observacao
                    });
                    break;

                default:
                    continue;
            }

            e.Slot = slot;
        }
    }

    // Junta os campos da tela com as linhas que não pertencem a nenhum campo (o que vai para equipamentos_os).
    public List<FormOsEquipamento> MontarEquipamentos()
    {
        var lista = Equipamentos.Where(e => e.Slot is null).ToList();

        void Adicionar(string slot, int idProduto, string? observacao, bool usarObsOriginal = false)
        {
            if (idProduto <= 0) return;

            var original = Equipamentos.FirstOrDefault(e => e.Slot == slot && e.IdProduto == idProduto);

            lista.Add(new FormOsEquipamento
            {
                IdProduto = idProduto,
                Quantidade = original?.Quantidade > 0 ? original.Quantidade : 1,
                Observacao = usarObsOriginal ? original?.Observacao : observacao,
                Slot = slot
            });
        }

        Adicionar(SlotProcessador, IdProcessador, null, usarObsOriginal: true);
        Adicionar(SlotPlacaMae, IdPlacaMae, Socket);
        Adicionar(SlotMemoria, IdMemoria, MemoriaMax);

        foreach (var hd in Armazenamentos)
        {
            lista.Add(new FormOsEquipamento
            {
                IdProduto = hd.IdProduto,
                Quantidade = hd.Quantidade > 0 ? hd.Quantidade : 1,
                Observacao = hd.Usado,
                Slot = SlotArmazenamento
            });
        }

        return lista;
    }

    private static string SemAcento(string valor) =>
        string.Concat(valor.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
}

public enum ModoDescontoOs { Percentual, Valor }

// Preço e desconto. O desconto incide sobre o VALOR UNITÁRIO e pode ser digitado em % ou em R$:
// guarda-se só o último modo digitado e o outro lado é calculado, então mudar quantidade
// ou valor unitário nunca deixa % e R$ fora de sincronia.
public abstract class FormOsItem
{
    public int Quantidade { get; set; } = 1;
    public decimal ValorUnitario { get; set; }
    public ModoDescontoOs Modo { get; set; } = ModoDescontoOs.Percentual;
    public decimal DescontoPercentual { get; set; }
    public decimal DescontoFixo { get; set; }

    // R$ de desconto por unidade.
    public decimal DescontoUnitario => Modo == ModoDescontoOs.Percentual
        ? CalculoNota.DescontoUnitario(ValorUnitario, DescontoPercentual)
        : Math.Min(DescontoFixo, Math.Max(ValorUnitario, 0));

    public decimal PercentualExibido => Modo == ModoDescontoOs.Percentual
        ? DescontoPercentual
        : CalculoNota.PercentualDoDesconto(ValorUnitario, DescontoUnitario);

    public decimal Bruto => Quantidade * ValorUnitario;
    public decimal DescontoTotal => Quantidade * DescontoUnitario;
    public decimal Total => Bruto - DescontoTotal;

    public void DefinirPercentual(decimal valor)
    {
        Modo = ModoDescontoOs.Percentual;
        DescontoPercentual = Math.Clamp(valor, 0, 100);
    }

    public void DefinirValor(decimal valor)
    {
        Modo = ModoDescontoOs.Valor;
        DescontoFixo = Math.Max(valor, 0);
    }

    // Ao sair do campo: % entre 0 e 100, R$ não negativo.
    public void NormalizarDescontos()
    {
        DescontoPercentual = Math.Clamp(DescontoPercentual, 0, 100);
        DescontoFixo = Math.Max(DescontoFixo, 0);
    }

    // Desconto gravado na OS: o % tem preferência, senão o R$ por unidade.
    public void CarregarDesconto(decimal percentual, decimal valor)
    {
        if (percentual > 0)
            DefinirPercentual(percentual);
        else if (valor > 0)
            DefinirValor(valor);
    }
}

public class FormOsServico : FormOsItem
{
    public int IdServico { get; set; }

    // Código do funcionário do técnico (0 = usuário sem vínculo em usuarios.id_funcionario).
    public int IdFuncionario { get; set; }

    [StringLength(30, ErrorMessage = "Aceita até 30 caracteres.")]
    public string Tecnico { get; set; } = "";
}

public class FormOsProduto : FormOsItem
{
    public int IdProduto { get; set; }
    public string Nome { get; set; } = "";
    public string Unidade { get; set; } = "";
    public string Aprovado { get; set; } = "APROVADO";
}

public class FormOsProcedimento
{
    public int IdProcedimento { get; set; }
    public string Nome { get; set; } = "";

    [StringLength(5, ErrorMessage = "Aceita até 5 caracteres.")]
    public string? Posicao { get; set; } = "";

    public DateTime? HoraFim { get; set; }
    public bool Checagem { get; set; }

    [StringLength(150, ErrorMessage = "Aceita até 150 caracteres.")]
    public string? Observacao { get; set; } = "";

    public void AlterarData(DateTime? data) =>
        HoraFim = data is { } d ? d.Date + (HoraFim?.TimeOfDay ?? TimeSpan.Zero) : null;

    public void AlterarHora(string? texto)
    {
        if (TimeSpan.TryParse(texto, CultureInfo.InvariantCulture, out var hora))
            HoraFim = (HoraFim?.Date ?? DateTime.Today) + hora;
    }
}

public class FormOsArmazenamento
{
    public int IdProduto { get; set; }
    public string Nome { get; set; } = "";
    public int Quantidade { get; set; } = 1;

    [StringLength(150, ErrorMessage = "Aceita até 150 caracteres.")]
    public string? Usado { get; set; }
}

public class FormOsEquipamento
{
    public int IdProduto { get; set; }
    public int Quantidade { get; set; }
    public string? Observacao { get; set; } = "";
    public int IdCategoriaProduto { get; set; }
    public string Nome { get; set; } = "";

    // Campo da tela que absorveu esta linha (null = linha preservada como está).
    public string? Slot { get; set; }
}
