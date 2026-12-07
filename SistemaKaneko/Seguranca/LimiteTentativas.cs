using System.Collections.Concurrent;

namespace SistemaKaneko.Seguranca;

// Limite de pedidos por chave numa janela deslizante, em memória (singleton; zera ao reiniciar o app).
// Usado no "Esqueceu a senha?" por IP e pelo texto digitado.
public class LimiteTentativas(TimeProvider relogio)
{
    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> pedidos = new();

    // Registra o pedido e devolve true; se a chave já atingiu o máximo, devolve false sem registrar.
    public bool Permitir(string chave, int maximo, TimeSpan janela)
    {
        var agora = relogio.GetUtcNow();
        var fila = pedidos.GetOrAdd(chave, _ => new Queue<DateTimeOffset>());

        lock (fila)
        {
            while (fila.Count > 0 && agora - fila.Peek() >= janela)
                fila.Dequeue();

            if (fila.Count >= maximo) return false;

            fila.Enqueue(agora);
        }

        // Faxina: chaves sem pedidos recentes não ficam na memória para sempre.
        if (pedidos.Count > 10_000)
        {
            foreach (var (k, f) in pedidos)
            {
                lock (f)
                {
                    if (f.Count == 0 || agora - f.Last() >= janela) pedidos.TryRemove(k, out _);
                }
            }
        }

        return true;
    }
}
