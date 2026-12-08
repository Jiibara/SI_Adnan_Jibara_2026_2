using Npgsql;
using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Tradução das recusas do banco nas mensagens das telas (Utils/ErroBanco.cs).
public class ErroBancoTestes
{
    private static PostgresException Erro(string sqlState) => new("erro", "ERROR", "ERROR", sqlState);

    [Theory]
    [InlineData("23505", "dup")]
    [InlineData("23503", "ref")]
    [InlineData("22001", "tam")]
    [InlineData("23514", "regra")]
    public void Escolhe_a_mensagem_pelo_codigo(string sqlState, string esperado) =>
        Assert.Equal(esperado, ErroBanco.Mensagem(Erro(sqlState), duplicado: "dup", referencia: "ref", tamanho: "tam", regra: "regra"));

    [Fact]
    public void Tamanho_tem_mensagem_padrao() =>
        Assert.Equal(ErroBanco.MensagemTamanho, ErroBanco.Mensagem(Erro("22001")));

    [Theory]
    [InlineData("23505")]  // tela não passou mensagem de duplicidade
    [InlineData("40001")]  // código não previsto
    public void Sem_mensagem_devolve_null_para_cair_no_catch_generico(string sqlState) =>
        Assert.Null(ErroBanco.Mensagem(Erro(sqlState), referencia: "ref"));
}
