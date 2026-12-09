namespace SistemaKaneko.Utils;

// Pedido de uma página das listas que crescem sempre (notas, contas, OS): a pesquisa, o período e a página
// vão para o banco, que devolve só as linhas da página e o total (Data/ListagemPaginada).
public sealed class ConsultaPaginada
{
    public const int TamanhoPadrao = 50;

    public string Texto { get; set; } = "";
    public int Pagina { get; set; } = 1;
    public int TamanhoPagina { get; set; } = TamanhoPadrao;

    // Corte do período (Utils/Periodo); null = tudo.
    public DateTime? Desde { get; set; } = Periodo.Desde(Periodo.Padrao);

    // Padrão do ILIKE para a pesquisa ("%texto%", com % _ \ escapados), ou null sem pesquisa.
    public string? Termo
    {
        get
        {
            var texto = Texto.Trim();
            if (texto.Length == 0) return null;

            var escapado = texto.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
            return $"%{escapado}%";
        }
    }

    public int Deslocamento => (Math.Max(Pagina, 1) - 1) * TamanhoPagina;
}

// Uma página da lista: os itens, quantos registros atendem ao filtro e, quando a tela pede, uma soma
// sobre todos eles (ex.: valor em aberto das contas), não só sobre a página.
public sealed record ResultadoPaginado<T>(List<T> Itens, int Total, int Pagina, int TamanhoPagina, decimal Soma = 0)
    : IResultadoPaginado
{
    public static ResultadoPaginado<T> Vazio { get; } = new([], 0, 1, ConsultaPaginada.TamanhoPadrao);

    public int TotalPaginas => Total == 0 ? 1 : (Total + TamanhoPagina - 1) / TamanhoPagina;

    // Posição do primeiro e do último registro da página (1-based), para "51–100 de 336".
    public int Primeiro => Total == 0 ? 0 : (Pagina - 1) * TamanhoPagina + 1;
    public int Ultimo => Math.Min(Total, Pagina * TamanhoPagina);

    public static int TotalPaginasDe(int total, int tamanho) => total == 0 ? 1 : (total + tamanho - 1) / tamanho;
}

// Parte da página que não depende do tipo dos itens (usada pelo Components/Paginador).
public interface IResultadoPaginado
{
    int Total { get; }
    int Pagina { get; }
    int TotalPaginas { get; }
    int Primeiro { get; }
    int Ultimo { get; }
}
