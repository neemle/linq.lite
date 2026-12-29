// Compiles a program with queries beside stand-in methods, with the records computed from its syntax tree.
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class QuerySites
{
    private const string Attribute = """
        namespace Neemle.LinqLite.Generated.Stand
        {
            [System.AttributeUsage(System.AttributeTargets.Method)]
            internal sealed class QuerySiteAttribute : System.Attribute
            {
                public QuerySiteAttribute(int version, string data)
                {
                }
            }

            [System.AttributeUsage(System.AttributeTargets.Method)]
            internal sealed class QueryGateAttribute : System.Attribute
            {
                public QueryGateAttribute(string chain)
                {
                }
            }

        """;

    public static (byte[] Image, byte[]? Symbols) Emit(
        string program,
        OptimizationLevel level = OptimizationLevel.Release,
        Action<List<StandIn>>? change = null,
        OutputKind kind = OutputKind.DynamicallyLinkedLibrary,
        bool embedded = false,
        bool doubled = false,
        bool gated = true,
        bool deterministic = true,
        string? keyFile = null)
    {
        var tree = Parsed(program, "File0.cs");
        var compilation = Compilation([tree], level, kind);
        compilation = compilation.WithOptions(compilation.Options.WithDeterministic(deterministic));
        if (keyFile is not null)
        {
            compilation = compilation.WithOptions(compilation.Options.WithCryptoKeyFile(keyFile)
                .WithStrongNameProvider(new DesktopStrongNameProvider()));
        }

        if (doubled)
        {
            compilation = compilation.AddSyntaxTrees(Parsed(program, "File1.cs", "SECOND"));
        }

        var stands = Stands(compilation.GetSemanticModel(tree), tree);
        change?.Invoke(stands);
        return Emitted(compilation.AddSyntaxTrees(Parsed(Text(stands, gated), "Stands.cs")), embedded);
    }

    public static (byte[] Image, byte[]? Symbols) Emitted(Compilation compilation, bool embedded = false)
    {
        using var image = new MemoryStream();
        using var symbols = new MemoryStream();
        var format = embedded ? DebugInformationFormat.Embedded : DebugInformationFormat.PortablePdb;
        var emitted = compilation.Emit(
            image, embedded ? null : symbols, options: new EmitOptions(debugInformationFormat: format));
        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));
        return (image.ToArray(), embedded ? null : symbols.ToArray());
    }

    // The same compilation with trees a PDB can be written for.
    public static CSharpCompilation Encoded(CSharpCompilation compilation) =>
        compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(compilation.SyntaxTrees.Select(tree =>
            CSharpSyntaxTree.ParseText(
                SourceText.From(tree.ToString(), Encoding.UTF8, SourceHashAlgorithm.Sha256),
                (CSharpParseOptions)tree.Options,
                tree.FilePath)));

    private static SyntaxTree Parsed(string text, string path, params string[] symbols) =>
        CSharpSyntaxTree.ParseText(
            SourceText.From(text, Encoding.UTF8, SourceHashAlgorithm.Sha256),
            CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest).WithPreprocessorSymbols(symbols),
            path);

    private static CSharpCompilation Compilation(SyntaxTree[] trees, OptimizationLevel level, OutputKind kind)
    {
        var like = (CSharpCompilation)Harness.Compiled(["class Referenced { static void Main() { } }"]).Output;
        return like.RemoveAllSyntaxTrees().AddSyntaxTrees(trees).WithOptions(like.Options.WithOutputKind(kind)
            .WithOptimizationLevel(level).WithDeterministic(true));
    }

    private static string Gates(IEnumerable<StandIn> stands) => string.Concat(stands
        .Select(stand => stand.Data[0])
        .Distinct()
        .Select((chain, at) => "\n\n[global::Neemle.LinqLite.Generated.Stand.QueryGateAttribute(\"" + chain + "\")]\n"
            + "public static bool Patched" + at + "() => false;"));

    private static string Text(IEnumerable<StandIn> stands, bool gated)
    {
        var all = stands.ToList();
        return Attribute
            + "public static class Stands\n{\n"
            + string.Join("\n\n", all.Where(one => !one.Instance).Select(one => one.Declaration))
            + (gated ? Gates(all) : string.Empty)
            + "\n}\npublic sealed class Others\n{\n"
            + string.Join("\n\n", all.Where(one => one.Instance).Select(one => one.Declaration))
            + "\n}\n}\n";
    }

    private static List<StandIn> Stands(SemanticModel model, SyntaxTree tree)
    {
        var stands = new List<StandIn>();
        var queries = tree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>().ToList();
        for (var chain = 0; chain < queries.Count; chain++)
        {
            var links = Links(model, queries[chain].Body).ToList();
            for (var link = 0; link < links.Count; link++)
            {
                stands.Add(Stand(tree, chain, link, links.Count, links[link], stands.Count));
            }
        }

        return stands;
    }

    private static IEnumerable<(IMethodSymbol Method, ExpressionSyntax Body)> Links(
        SemanticModel model,
        QueryBodySyntax body)
    {
        foreach (var clause in body.Clauses.OfType<WhereClauseSyntax>())
        {
            var bound = (IMethodSymbol)model.GetQueryClauseInfo(clause).OperationInfo.Symbol!;
            yield return (bound, clause.Condition);
        }

        if (body.SelectOrGroup is SelectClauseSyntax select
            && model.GetSymbolInfo(select).Symbol is IMethodSymbol method)
        {
            yield return (method, select.Expression);
        }
    }

    private static StandIn Stand(
        SyntaxTree tree,
        int chain,
        int link,
        int links,
        (IMethodSymbol Method, ExpressionSyntax Body) clause,
        int number)
    {
        var bound = clause.Method;
        var full = bound.ReducedFrom is { } from ? from.Construct([.. bound.TypeArguments]) : bound;
        var start = clause.Body.GetLocation().GetLineSpan().StartLinePosition;
        return new StandIn
        {
            Name = "Taken" + number,
            Method = bound.Name,
            Returns = Spelled(full.ReturnType),
            Source = Spelled(full.Parameters[0].Type),
            Argument = Spelled(full.Parameters[1].Type),
            Data =
            [
                "c" + chain, link.ToString(), links.ToString(), bound.Name, "SHA256",
                Convert.ToHexStringLower([.. tree.GetText().GetChecksum()]),
                (start.Line + 1).ToString(), (start.Character + 1).ToString(),
            ],
        };
    }

    private static string Spelled(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
