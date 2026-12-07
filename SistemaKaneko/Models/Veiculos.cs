namespace SistemaKaneko.Models;

public class Veiculos
{
    public int IdVeiculo { get; set; }
    public string? Modelo { get; set; }
    public int? IdMarca { get; set; }
    public string? PlacaVeiculo { get; set; }
    public string? PlacaMercoSul { get; set; }
    public int? IdEstado { get; set; }
    public string? CodANTT { get; set; }
    public bool? Ativo { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAlteracao { get; set; }
    public int? IdUsuarioUltimaAlteracao { get; set; }
    public Estados? Estado { get; set; }
    public Marcas? Marca { get; set; }
}