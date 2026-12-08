using Npgsql;

namespace SistemaKaneko.Utils;

// Traduz as recusas do banco por restrição (PostgresException.SqlState) na mensagem da tela.
// Cada tela passa as próprias mensagens (os casos de uso documentam o texto exato); o que ela não passar
// devolve null e cai no catch genérico seguinte (log + "Não foi possível ..."). Uso:
//
//   catch (PostgresException ex) when (ErroBanco.Mensagem(ex,
//       duplicado: "Já existe um estado cadastrado com esses dados.",
//       referencia: "O país selecionado não existe mais no cadastro.") is { } mensagemErro)
//   {
//       MostrarToast(mensagemErro, false);
//   }
public static class ErroBanco
{
    public const string MensagemTamanho = "Um dos campos informados excede o limite de caracteres permitido.";

    // duplicado:  23505, índice único (registro repetido).
    // referencia: 23503, chave estrangeira: ao gravar, um registro escolhido não existe mais;
    //             ao excluir, o registro está em uso em outro cadastro ou documento.
    // tamanho:    22001, texto maior que a coluna (padrão: MensagemTamanho).
    // regra:      23514, restrição CHECK da tabela.
    public static string? Mensagem(
        PostgresException ex,
        string? duplicado = null,
        string? referencia = null,
        string? tamanho = MensagemTamanho,
        string? regra = null) =>
        ex.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => duplicado,
            PostgresErrorCodes.ForeignKeyViolation => referencia,
            PostgresErrorCodes.StringDataRightTruncation => tamanho,
            PostgresErrorCodes.CheckViolation => regra,
            _ => null
        };
}
