using SistemaKaneko.Utils;

namespace SistemaKaneko.Tests.Unidade;

// Validação e formatação de CPF/CNPJ (Utils/Documentos.cs).
public class DocumentosTestes
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    public void Cpf_valido(string cpf) => Assert.True(Documentos.CpfValido(cpf));

    [Theory]
    [InlineData("52998224724")]  // dígito verificador errado
    [InlineData("11111111111")]  // sequência repetida passa na conta, mas não é CPF
    [InlineData("5299822472")]   // tamanho errado
    public void Cpf_invalido(string cpf) => Assert.False(Documentos.CpfValido(cpf));

    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11444777000161")]
    public void Cnpj_valido(string cnpj) => Assert.True(Documentos.CnpjValido(cnpj));

    [Theory]
    [InlineData("11222333000182")]
    [InlineData("00000000000000")]
    [InlineData("1122233300018")]
    public void Cnpj_invalido(string cnpj) => Assert.False(Documentos.CnpjValido(cnpj));

    [Fact]
    public void Digitos_remove_mascara() =>
        Assert.Equal("52998224725", Documentos.Digitos("529.982.247-25"));

    [Fact]
    public void Formata_cpf_e_cnpj_pelo_tamanho()
    {
        Assert.Equal("529.982.247-25", Documentos.FormatarDocumento("52998224725"));
        Assert.Equal("11.222.333/0001-81", Documentos.FormatarDocumento("11222333000181"));
    }

    [Theory]
    [InlineData("123456789", "12.345.678-9")]
    [InlineData("12.345.678-9", "12.345.678-9")]
    [InlineData("12345678x", "12.345.678-X")]
    [InlineData("1234567", "123.456-7")]
    [InlineData("1234567890", "123.456.789-0")]
    [InlineData("12345678901", "12345678901")]   // longo demais para a máscara
    [InlineData("mg-12.345.678", "MG-12.345.678")] // letras no meio: fica como digitado
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Formata_rg(string? valor, string esperado) =>
        Assert.Equal(esperado, Documentos.FormatarRg(valor));

    [Theory]
    [InlineData("abc1234", "ABC-1234")]
    [InlineData("ABC 1234", "ABC-1234")]
    [InlineData("abc1d23", "ABC1D23")]
    [InlineData("ABC-1D23", "ABC1D23")]
    [InlineData(null, "")]
    public void Formata_placa(string? valor, string esperado) =>
        Assert.Equal(esperado, Documentos.FormatarPlaca(valor));
}
