using SistemaKaneko.Utils;

namespace SistemaKaneko.Components;

// Estado de uma lista paginada no servidor (notas, contas, OS): consulta (texto, página, período), a página
// carregada e o "carregando" da primeira carga. A tela chama CarregarAsync com o método do repositório e
// trata o erro; pesquisa digitada espera uma pausa (PesquisarAsync) para não consultar a cada tecla.
public sealed class ListaPaginada<T> : IDisposable
{
    public const int AtrasoPesquisaMs = 350;

    private int versao;
    private CancellationTokenSource? espera;

    public ConsultaPaginada Consulta { get; } = new();
    public ResultadoPaginado<T> Resultado { get; private set; } = ResultadoPaginado<T>.Vazio;
    public List<T> Itens => Resultado.Itens;

    // Só a primeira carga mostra "Carregando..."; as seguintes trocam a página no lugar.
    public bool Carregando { get; private set; } = true;

    public string Texto => Consulta.Texto;
    public int? Periodo { get; private set; } = Utils.Periodo.Padrao;

    // Busca a página atual. Se outra carga começou enquanto esta esperava o banco, o resultado
    // desta é descartado (a lista mostra sempre a resposta da última pesquisa).
    public async Task CarregarAsync(Func<ConsultaPaginada, Task<ResultadoPaginado<T>>> buscar)
    {
        var minha = ++versao;

        try
        {
            var resultado = await buscar(Consulta);
            if (minha == versao)
                Resultado = resultado;
        }
        finally
        {
            if (minha == versao)
                Carregando = false;
        }
    }

    // Guarda o texto e espera o usuário parar de digitar. true = carregar agora (volta para a página 1);
    // false = outra tecla chegou depois, essa chamada desiste.
    public async Task<bool> PesquisarAsync(string texto)
    {
        Consulta.Texto = texto ?? "";
        return await EsperarAsync();
    }

    // Mesmo atraso para outros filtros digitados ou escolhidos (ex.: filtros das contas avulsas).
    public async Task<bool> EsperarAsync()
    {
        espera?.Cancel();
        espera?.Dispose();
        espera = new CancellationTokenSource();

        try
        {
            await Task.Delay(AtrasoPesquisaMs, espera.Token);
        }
        catch (TaskCanceledException)
        {
            return false;
        }

        Consulta.Pagina = 1;
        return true;
    }

    public void IrPara(int pagina) => Consulta.Pagina = pagina;

    public void AlterarPeriodo(int? dias)
    {
        Periodo = dias;
        Consulta.Desde = Utils.Periodo.Desde(dias);
        Consulta.Pagina = 1;
    }

    public void Dispose()
    {
        espera?.Cancel();
        espera?.Dispose();
    }
}
