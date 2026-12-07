using SistemaKaneko.Data;

namespace SistemaKaneko.Tests.Unidade;

// A OS é considerada fechada/cancelada pelo NOME da situação (pedido do dono do sistema).
// Estes testes documentam a regra: se ela mudar, eles mostram o efeito.
public class SituacaoOsTestes
{
    [Theory]
    [InlineData("FECHADA")]
    [InlineData("CONCLUÍDA")]
    [InlineData("ENTREGUE")]
    [InlineData("FINALIZADA")]
    [InlineData("CANCELADA")]
    public void Fecha_a_os(string situacao) => Assert.True(OrdemServicoRepository.SituacaoFechada(situacao));

    [Theory]
    [InlineData("ABERTA")]
    [InlineData("AGUARDANDO PEÇA")]
    [InlineData("")]
    [InlineData(null)]
    public void Mantem_a_os_aberta(string? situacao) => Assert.False(OrdemServicoRepository.SituacaoFechada(situacao));

    [Theory]
    [InlineData("FECHADA", true)]
    [InlineData("ENTREGUE", true)]
    [InlineData("CANCELADA", false)]  // fechada, mas cancelada não gera nota
    [InlineData("ABERTA", false)]
    public void So_os_fechada_e_nao_cancelada_pode_ser_faturada(string situacao, bool faturavel) =>
        Assert.Equal(faturavel, OrdemServicoRepository.SituacaoFaturavel(situacao));
}
