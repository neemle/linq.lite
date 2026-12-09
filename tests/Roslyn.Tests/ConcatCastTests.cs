using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

internal static class ConcatCastTests
{
    private const string Refusal = "the operand of Concat cannot be evaluated before the calls in front of it";

    private const string Types = """
        using System.Collections.Generic;
        using System.Linq;
        public sealed class Loud { public static implicit operator int(Loud value) => 0; }
        public sealed class Cv { public static explicit operator int[](Cv value) => new int[1]; }
        public sealed class Wrap { public int[] Items = new int[1]; }
        """;

    private static readonly string[] Refused =
    [
        "(int[])cv", "(int[])Make()", "(int[])new int[] { e }", "(int[])w.Items", "(int[])Field"
    ];

    internal static readonly (string Name, Action Check)[] All =
    [
        .. Refused.Select(operand => (
            $"a cast that cannot move is refused as the operand of a Concat behind a Concat: {operand}",
            (Action)(() => RequireRefused($"a.Concat(b).Concat({operand}).Count()")))),
        ("a cast of a type parameter that is a class is refused as the operand of a Concat behind a Concat",
            RefusedTypeParameter),
        ("a cast of null behind a Concat is read as a plan with the whole cast as its argument", NullCast),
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
                    int[] a, int[] b, object o, Cv cv, Wrap w, Loud e{{parameters}}) {{where}} =>
                    {{call}};
            }
            """);
        var root = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.ToString() == call);
        return PlanReader.Read(root, compilation.Model, new SiteId(7));
    }

    private static void RequireRefused(string call, string generic = "", string parameters = "", string where = "")
    {
        var outcome = Read(call, generic, parameters, where);
        Harness.Require(outcome is PlanOutOfScope { Why: Refusal }, call + " was not refused: " + Describe(outcome));
    }

    private static string Describe(PlanOutcome outcome) =>
        outcome is PlanOutOfScope scope ? scope.Why : "read as a plan";

    private static void RefusedTypeParameter() =>
        RequireRefused("a.Concat(b).Concat((TList)o).Count()", "<TList>", ", TList list",
            "where TList : class, IEnumerable<int>");

    private static void NullCast()
    {
        var outcome = Read("a.Concat(b).Concat((int[])null!).Count()");
        Harness.Require(outcome is PlanRead, "a cast of null was not read as a plan: " + Describe(outcome));
        var texts = ((PlanRead)outcome).Set.Outer.Arguments.OfType<TextArgument>().Select(t => t.Text).ToList();
        Harness.Require(texts[^1] == "(int[])null!", "the argument of the null cast was " + texts[^1]);
    }
}
