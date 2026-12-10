using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

internal static class ConcatCastTests
{
    private const string Types = """
        using System.Collections.Generic;
        using System.Linq;
        public sealed class Loud { public static implicit operator int(Loud value) => 0; }
        public sealed class Cv { public static explicit operator int[](Cv value) => new int[1]; }
        public sealed class Wrap { public int[] Items = new int[1]; }
        """;

    internal static readonly (string Name, Action Check)[] All =
    [
        ("an operand behind a Concat is the argument as written, a cast that can fail or convert included",
            () => RequireArgument("a.Concat(b).Concat((int[])cv).Count()", "(int[])cv")),
        ("an argument that holds a dynamic value anywhere is declined, whatever its static type",
            () => RequireDeclined("a.Concat(b).Concat(new int[] { d }).Count()")),
    ];

    private static PlanOutcome Read(string call, string generic = "", string parameters = "", string where = "")
    {
        var compilation = Compilations.Of($$"""
            {{Types}}
            public static class C
            {
                public static int[] Field = new int[1];
                public static int[] Make() => new int[1];
                public static int M{{generic}}(
                    int[] a, int[] b, object o, dynamic d, Cv cv, Wrap w, Loud e{{parameters}}) {{where}} =>
                    {{call}};
            }
            """);
        var root = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.ToString() == call);
        return PlanReader.Read(root, compilation.Model, new SiteId(7));
    }

    private static void RequireDeclined(string call)
    {
        var outcome = Read(call);
        Harness.Require(outcome is PlanOutOfScope, call + " was read as a plan");
    }

    private static void RequireArgument(string call, string expected)
    {
        var outcome = Read(call);
        Harness.Require(outcome is PlanRead, call + " was not read as a plan");
        var texts = ((PlanRead)outcome).Set.Outer.Arguments.OfType<TextArgument>().Select(t => t.Text).ToList();
        Harness.Require(texts[^1] == expected, call + ": the argument of the operand was " + texts[^1]);
    }
}
