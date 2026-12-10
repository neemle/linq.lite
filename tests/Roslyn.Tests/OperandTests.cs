using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

// The operand policy (6.3, rule 3): which operands may be evaluated when the helper is called instead of where the BCL evaluates them.
internal static class OperandTests
{
    private static bool Pure(string operand) => Policy(operand, lazy: false);

    private static bool Lazy(string operand) => Policy(operand, lazy: true);

    private static bool Policy(string operand, bool lazy)
    {
        var compilation = Compilations.Of($$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            namespace System.Collections.Generic { public sealed class LookAlike { } }
            public sealed class Loud { public static implicit operator int(Loud value) => 0; }
            public static class Adders { public static void Add(this List<int> list, string text) { } }
            public static class C
            {
                public static object Probe(int[] a, string s, int n, List<int> list, Loud loud)
                {
                    int i = 0;
                    return Take({{operand}});
                }
                private static object Take(object value) => value;
                private static int Effect() => 1;
            }
            """);
        var invocation = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First(c => c.Expression.ToString() == "Take");
        var expression = invocation.ArgumentList.Arguments[0].Expression;
        return lazy ? OperandPolicy.LazyOperand(expression, compilation.Model) : OperandPolicy.PureOperand(expression, compilation.Model);
    }

    internal static void PureOperands()
    {
        string[] operands =
        [
            "null", "7", "\"text\"", "s", "n", "(s)", "-1", "(object)s", "new[] { 1, 2 }", "new int[] { n }",
            "new List<int>()", "new List<int> { 1, n }", "new List<int> { 'c' }",
        ];
        foreach (var operand in operands)
            Harness.Require(Pure(operand), operand + " is pure");
    }

    internal static void ImpureOperands()
    {
        string[] operands =
        [
            "Effect()", "a.Length", "i++", "a[0]", "n + 1", "new List<int>(list)", "new List<int> { Effect() }",
            "new HashSet<int> { n }", "new HashSet<int> { 1 }", "new List<int> { \"abc\" }",
            "new List<int> { 1, \"abc\" }", "new List<int> { loud }", "new System.Collections.Generic.LookAlike()",
            "new int[] { Effect() }", "new int[] { 1, Effect() }", "new[] { n, Effect() }",
            "new SortedSet<int> { n }", "new int[Effect()]", "(object)n", "list.Count", "s.ToString()",
            "a.Select(x => x)", "new System.Text.StringBuilder()"
        ];
        foreach (var operand in operands)
            Harness.Require(!Pure(operand), operand + " is not pure");
    }

    internal static void LazyOperands()
    {
        foreach (var operand in new[] { "a", "a.Where(x => x > 1)", "a.Select(x => x + 1).Skip(1)", "list.Take(2)", "a.Concat(list)", "a.Where(x => x > 1).Append(3)" })
            Harness.Require(Lazy(operand), operand + " is a lazy operand");
        foreach (var operand in new[] { "a.Count()", "a.ToArray()", "Effect().ToString()", "a.OrderBy(x => x)", "a.Where(x => x > 1).Take(Effect())" })
            Harness.Require(!Lazy(operand), operand + " is not a lazy operand");
    }
}
