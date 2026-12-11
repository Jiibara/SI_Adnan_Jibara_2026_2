namespace SistemaKaneko.Utils;

public static class Dinheiro
{
    // Arredondamento comercial no centavo: 0,005 vai para 0,01. O padrão do .NET (Math.Round sem modo)
    // arredonda meio centavo para o par e daria 0,00.
    public static decimal Arredondar(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
