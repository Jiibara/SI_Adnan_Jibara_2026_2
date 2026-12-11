using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace SistemaKaneko.Tests.Unidade;

// O projeto é um só, dividido em pastas: Backend/ (modelos, repositórios, regras, banco, e-mail) e Frontend/
// (telas, componentes, estado das telas, autorização das páginas). As pastas sozinhas não impedem o Backend de
// usar uma tela; este teste lê o código-fonte e falha se algum arquivo do Backend citar um tipo do Frontend.
public class DivisaoFrontendBackendTestes
{
    private static readonly string Projeto = LocalizarProjeto();

    // Parte do caminho deste arquivo-fonte (gravado na compilação), e não da pasta de saída do build,
    // que pode estar em qualquer lugar.
    private static string LocalizarProjeto([CallerFilePath] string arquivo = "")
    {
        for (var pasta = new FileInfo(arquivo).Directory; pasta is not null; pasta = pasta.Parent)
        {
            var projeto = Path.Combine(pasta.FullName, "SistemaKaneko");
            if (File.Exists(Path.Combine(pasta.FullName, "SistemaKaneko.sln")) && Directory.Exists(projeto))
                return projeto;
        }

        throw new InvalidOperationException("Pasta do projeto SistemaKaneko não encontrada a partir de " + arquivo);
    }

    private static IEnumerable<string> Arquivos(string pasta, string padrao) =>
        Directory.EnumerateFiles(Path.Combine(Projeto, pasta), padrao, SearchOption.AllDirectories);

    // Tipos declarados no Frontend: classes/records/enums dos .cs e os componentes (nome do .razor).
    private static HashSet<string> TiposDoFrontend()
    {
        var declaracao = new Regex(@"\b(?:class|record|enum|interface|struct)\s+(\w+)");
        var tipos = Arquivos("Frontend", "*.cs")
            .SelectMany(f => declaracao.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
            .ToHashSet();

        foreach (var razor in Arquivos("Frontend", "*.razor"))
            tipos.Add(Path.GetFileNameWithoutExtension(razor));

        tipos.Remove("_Imports");
        return tipos;
    }

    [Fact]
    public void Pastas_existem_e_nada_ficou_fora_delas()
    {
        Assert.True(Directory.Exists(Path.Combine(Projeto, "Backend")));
        Assert.True(Directory.Exists(Path.Combine(Projeto, "Frontend")));

        var soltos = Directory.EnumerateFiles(Projeto, "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Projeto, "*.razor", SearchOption.AllDirectories))
            .Select(f => Path.GetRelativePath(Projeto, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith("Backend/") && !f.StartsWith("Frontend/") &&
                        !f.StartsWith("obj/") && !f.StartsWith("bin/") && f != "Program.cs")
            .ToList();

        Assert.Empty(soltos);
        Assert.Empty(Arquivos("Backend", "*.razor"));
    }

    [Fact]
    public void Backend_nao_usa_nada_do_Frontend()
    {
        var tipos = TiposDoFrontend();

        // Só o nome usado como tipo: "X nome", "X?", "X<", "X.Membro", "new X(", "typeof(X)". Um membro de mesmo
        // nome ("c.Condicao", "Condicao { get; set; }", "Console.Error") não conta.
        var usoComoTipo = new Regex(@"(?<![.\w])([A-Z]\w*)(?=\??\s+[a-z_]\w*|\?|<|\.[A-Z]|\s*\()");

        var violacoes = Arquivos("Backend", "*.cs")
            .SelectMany(arquivo =>
            {
                // Comentários podem citar telas ("mostrado em <ParcelasNota>"); só o código conta.
                var codigo = Regex.Replace(File.ReadAllText(arquivo), @"//[^\n]*|/\*.*?\*/", "", RegexOptions.Singleline);
                var nome = Path.GetRelativePath(Projeto, arquivo);

                var usos = usoComoTipo.Matches(codigo).Select(m => m.Groups[1].Value).Where(tipos.Contains).Distinct()
                    .Select(t => $"{nome}: {t}");

                if (codigo.Contains("SistemaKaneko.Telas") || codigo.Contains("SistemaKaneko.Components"))
                    usos = usos.Append($"{nome}: namespace do Frontend");

                return usos;
            })
            .ToList();

        Assert.Empty(violacoes);
    }
}
