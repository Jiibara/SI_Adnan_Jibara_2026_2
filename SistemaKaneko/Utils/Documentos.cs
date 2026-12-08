using System.Text;

namespace SistemaKaneko.Utils;

// Máscaras e validação de CPF, CNPJ, CEP e telefone usadas nos cadastros de pessoas
// (clientes, fornecedores, transportadores, funcionários) e nas consultas deles.
// Importado em _Imports.razor com "using static": as telas chamam Digitos(...), CpfValido(...) etc. direto.
public static class Documentos
{
    public const string MascaraCpf = "000.000.000-00";
    public const string MascaraCnpj = "00.000.000/0000-00";

    public static string Digitos(string? valor) =>
        new((valor ?? "").Where(char.IsDigit).ToArray());

    // Aplica a máscara, onde cada '0' recebe o próximo dígito.
    public static string Mascara(string digitos, string mascara)
    {
        var sb = new StringBuilder();
        var posicao = 0;

        foreach (var caractere in mascara)
        {
            if (posicao >= digitos.Length) break;

            if (caractere == '0') sb.Append(digitos[posicao++]);
            else sb.Append(caractere);
        }

        return sb.ToString();
    }

    // CPF ou CNPJ conforme a quantidade de dígitos (até 11 = CPF).
    public static string FormatarDocumento(string? valor)
    {
        var d = Digitos(valor);
        if (d.Length > 14) d = d[..14];

        return Mascara(d, d.Length <= 11 ? MascaraCpf : MascaraCnpj);
    }

    // CPF quando o tipo de pessoa é "PF"; qualquer outro tipo formata como CNPJ.
    public static string FormatarDocumento(string? valor, string? tipo)
    {
        var d = Digitos(valor);
        var pf = tipo == "PF";
        var max = pf ? 11 : 14;

        if (d.Length > max) d = d[..max];

        return Mascara(d, pf ? MascaraCpf : MascaraCnpj);
    }

    public static string FormatarFone(string? valor)
    {
        var d = Digitos(valor);
        if (d.Length > 11) d = d[..11];

        return Mascara(d, d.Length > 10 ? "(00) 00000-0000" : "(00) 0000-0000");
    }

    public static string FormatarCep(string? valor)
    {
        var d = Digitos(valor);
        if (d.Length > 8) d = d[..8];

        return Mascara(d, "00000-000");
    }

    // RG: o formato muda de estado para estado, então a máscara é montada da direita para a esquerda:
    // o último caractere é o dígito verificador (pode ser X) e o resto vai em grupos de 3
    // (123456789 → 12.345.678-9, 12345678X → 1.234.567-X). Se houver letras fora do dígito final
    // (MG-12.345.678) ou mais de 10 caracteres, devolve o texto em maiúsculas sem mexer.
    public static string FormatarRg(string? valor)
    {
        var texto = (valor ?? "").Trim().ToUpperInvariant();
        var s = new string(texto.Where(char.IsLetterOrDigit).ToArray());

        if (s.Length < 2) return s;
        if (s[..^1].Any(c => !char.IsDigit(c)) || !(char.IsDigit(s[^1]) || s[^1] == 'X')) return texto;
        if (s.Length > 10) return s;

        var corpo = s[..^1];
        var sb = new StringBuilder();
        for (var i = 0; i < corpo.Length; i++)
        {
            if (i > 0 && (corpo.Length - i) % 3 == 0) sb.Append('.');
            sb.Append(corpo[i]);
        }

        return $"{sb}-{s[^1]}";
    }

    // Placa no padrão antigo (ABC1234 → ABC-1234). Mercosul (ABC1D23) e outros formatos ficam só
    // com letras e números, em maiúsculas.
    public static string FormatarPlaca(string? valor)
    {
        var s = new string((valor ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

        return PlacaAntiga(s) ? $"{s[..3]}-{s[3..]}" : s;
    }

    // Recebe a placa sem separadores: ABC1234.
    public static bool PlacaAntiga(string s) =>
        s.Length == 7 && s[..3].All(char.IsAsciiLetterUpper) && s[3..].All(char.IsAsciiDigit);

    // Recebe a placa sem separadores: ABC1D23.
    public static bool PlacaMercosul(string s) =>
        s.Length == 7 && s[..3].All(char.IsAsciiLetterUpper) && char.IsAsciiDigit(s[3])
        && char.IsAsciiLetterUpper(s[4]) && s[5..].All(char.IsAsciiDigit);

    // Recebe só os dígitos. Rejeita tamanho errado e sequências repetidas (111.111.111-11).
    public static bool CpfValido(string cpf)
    {
        if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;

        static int Digito(string baseCpf, int pesoInicial)
        {
            var soma = 0;
            for (var i = 0; i < baseCpf.Length; i++)
                soma += (baseCpf[i] - '0') * (pesoInicial - i);

            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }

        var d1 = Digito(cpf[..9], 10);
        var d2 = Digito(cpf[..9] + d1, 11);

        return cpf[9] - '0' == d1 && cpf[10] - '0' == d2;
    }

    // Recebe só os dígitos. Rejeita tamanho errado e sequências repetidas.
    public static bool CnpjValido(string cnpj)
    {
        if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1) return false;

        static int Digito(string baseCnpj, int[] pesos)
        {
            var soma = 0;
            for (var i = 0; i < baseCnpj.Length; i++)
                soma += (baseCnpj[i] - '0') * pesos[i];

            var resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }

        int[] pesos1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] pesos2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

        var d1 = Digito(cnpj[..12], pesos1);
        var d2 = Digito(cnpj[..12] + d1, pesos2);

        return cnpj[12] - '0' == d1 && cnpj[13] - '0' == d2;
    }
}
