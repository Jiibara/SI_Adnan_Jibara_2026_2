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
