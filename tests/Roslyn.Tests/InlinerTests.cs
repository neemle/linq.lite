using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

// The rules of the lambda inliner (LINQ-97) on small compilations: a lambda that passes becomes a local function with its captured variables as parameters, and every rule that keeps the delegate does keep it.
internal static class InlinerTests
{
    private static (string? Text, LambdaInliner Inliner) Inline(string members, string lambda, string prefix = "")
    {
        var compilation = Compilations.Of($$"""
            using System;
            using System.Linq;
            {{prefix}}
            public class C
            {
                private int field;
                private static int Hidden(int x) => x;
                public static int Plain(int x) => x;
                {{members}}
                public int Probe(int[] a, int cap, string text)
                {
                    int written = 0;
                    Action touch = () => written++;
                    const int K = 3;
                    Func<int, int> f = {{lambda}};
                    return f(1);
                }
            }
            """);
        var node = compilation.Tree.GetRoot().DescendantNodes().OfType<LambdaExpressionSyntax>().First(l => l.ToString() == lambda);
        var invoke = ((INamedTypeSymbol)compilation.Model.GetTypeInfo(node).ConvertedType!).DelegateInvokeMethod!;
        var inliner = new LambdaInliner(compilation.Model, type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        return (inliner.TryInline(node, invoke, "__arg0_0"), inliner);
    }

    internal static void Inlined()
    {
        var (plain, _) = Inline("", "x => x * 2");
        Harness.Require(plain != null && plain.Contains("__arg0_0(int x)", StringComparison.Ordinal) && plain.Contains("AggressiveInlining", StringComparison.Ordinal), "a plain lambda is a local function: " + plain);
        var (qualified, _) = Inline("", "x => C.Plain(x) + Math.Abs(x)");
        Harness.Require(qualified != null && qualified.Contains("global::System.Math.Abs", StringComparison.Ordinal) && qualified.Contains("global::C.Plain", StringComparison.Ordinal), "names are written back fully qualified: " + qualified);
        var (captured, inliner) = Inline("", "x => x + cap");
        Harness.Require(captured != null && inliner.CapturedParameters.Count == 1 && inliner.CapturedParameters[0].Argument == "cap" && inliner.CapturedParameters[0].Parameter.EndsWith("__c0", StringComparison.Ordinal), "a captured variable becomes a parameter passed by value after the others");
        Harness.Require(inliner.LocalFunctionsFor("__arg0_0(1)").Contains("__arg0_0", StringComparison.Ordinal) && inliner.LocalFunctionsFor("nothing").Length == 0, "only the local functions a body calls are inserted");
    }

    internal static void DelegatesKept()
    {
        foreach (var (lambda, why) in new[]
        {
            ("x => x + field", "an instance member of the enclosing type"),
            ("x => Hidden(x)", "a private member the helper cannot reach"),
            ("x => x + K", "a constant local"),
            ("x => x + written", "a variable that another lambda writes"),
            ("x => a.Count(y => y > x)", "a nested lambda and LINQ"),
            ("x => text.Length + x", "a member read of a captured string is fine, but extension and LINQ are not"),
        })
        {
            var (text, _) = Inline("", lambda);
            if (why.StartsWith("a member read", StringComparison.Ordinal)) { Harness.Require(text != null, lambda + " should be inlined: " + why); continue; }
            Harness.Require(text == null, lambda + " must keep the delegate: " + why);
        }
        var (suppressed, _) = Inline("", "x => x + 1", "#pragma warning disable CS0168\n");
        Harness.Require(suppressed == null, "a lambda under a warning suppression keeps the delegate");
        var (obsolete, _) = Inline("", "x => x + 1", "");
        Harness.Require(obsolete != null, "control: the same lambda without the pragma is inlined");
    }
}
