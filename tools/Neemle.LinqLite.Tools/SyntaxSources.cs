using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class SyntaxSources
{
    public static CompilationUnitSyntax Read(string root, string path)
    {
        var file = Path.IsPathRooted(path) ? path : Path.Join(root, path);
        return Parse(File.ReadAllText(file), path);
    }

    public static CompilationUnitSyntax Parse(string text, string path)
    {
        var unit = CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot();
        var error = unit.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
        if (error is not null)
        {
            throw new ToolFailure($"{path}: does not parse: {error.GetMessage()}");
        }

        if (unit.DescendantTrivia().Any(IsConditional))
        {
            throw new ToolFailure($"{path}: a conditional-compilation directive hides code from a syntax count");
        }

        return unit;
    }

    private static bool IsConditional(SyntaxTrivia trivia)
    {
        return trivia.Kind() is SyntaxKind.IfDirectiveTrivia or SyntaxKind.ElifDirectiveTrivia
            or SyntaxKind.ElseDirectiveTrivia;
    }
}
