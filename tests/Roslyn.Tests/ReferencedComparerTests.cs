using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

internal static class ReferencedComparerTests
{
    private const string Referenced = """
        namespace System.Collections.Generic
        {
            public abstract class EqualityComparer<T>
            {
                public static IEqualityComparer<T> Default => throw new System.InvalidOperationException("getter ran");
            }
        }
        """;

    private const string Header = "extern alias Fake; using System.Collections.Generic; using System.Linq; ";

    internal static void ReferencedLookAlike()
    {
        var compilation = Compilations.Referencing(
            Header + "public static class C { public static bool M(int[] a, int[] b) => "
            + "a.Concat(b).Contains(1, Fake::System.Collections.Generic.EqualityComparer<int>.Default); }",
            "Fake", Referenced);
        Harness.Require(!ConcatOperands.Moves(LastArgument(compilation), compilation.Model),
            "a type of a referenced assembly with the name of EqualityComparer<T> was taken for the framework one");
    }

    internal static void FrameworkComparers()
    {
        var shapes = new[]
        {
            "a.Concat(b).Contains(1, EqualityComparer<int>.Default)",
            "a.Concat(b).Order(Comparer<int>.Default).Count()",
        };
        foreach (var shape in shapes)
        {
            var compilation = Compilations.Referencing(
                Header + "public static class C { public static object M(int[] a, int[] b) => " + shape + "; }",
                "Fake", Referenced);
            Harness.Require(ConcatOperands.Moves(LastArgument(compilation), compilation.Model),
                shape + ": the default comparer of the framework did not move with a library of an alias in the build");
        }
    }

    private static ExpressionSyntax LastArgument(Compilations.Result compilation) =>
        compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(IsComparing)
            .ArgumentList.Arguments[^1].Expression;

    private static bool IsComparing(InvocationExpressionSyntax call) =>
        call.ArgumentList.Arguments.Count >= 1
        && call.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Contains" or "Order" };
}
