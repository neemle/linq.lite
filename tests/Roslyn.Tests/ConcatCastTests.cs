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

    private static readonly string[] Deferred = ["(int[])o", "((int[])o)", "(List<int>)o"];

    private static readonly string[] Refused =
    [
        "(int[])cv", "(int[])Make()", "(int[])new int[] { e }", "(int[])(object)new int[] { e }", "(int[])w.Items",
        "(int[])Field",
    ];

    private static readonly string[] Dynamic =
    [
        "(int[])d", "((int[])d)", "(List<int>)d", "(int[])(int[])d",
    ];

    internal static readonly (string Name, Action Check)[] All =
    [
        .. Refused.Select(operand => (
            $"a cast that cannot move is refused as the operand of a Concat behind a Concat: {operand}",
            (Action)(() => RequireRefused($"a.Concat(b).Concat({operand}).Count()")))),
        ("a cast to a type parameter that is no class is refused as the operand of a Concat behind a Concat",
            RefusedTypeParameter),
        ("a cast of null behind a Concat is read as a plan with the whole cast as its argument", NullCast),
        .. Deferred.Select(operand => (
            $"the read inside a cast is the argument of a Concat behind a Concat: {operand}",
            (Action)(() => RequireArgument($"a.Concat(b).Concat({operand}).Count()", "o")))),
        ("the read of a local with as is the argument of a Concat behind a Concat as it is",
            () => RequireArgument("a.Concat(b).Concat(o as int[]).Count()", "o as int[]")),
        .. Dynamic.Select(operand => (
            $"a cast of a dynamic value is refused as the operand of a Concat behind a Concat: {operand}",
            (Action)(() => RequireRefused($"a.Concat(b).Concat({operand}).Count()")))),
        ("a dynamic value with as is refused as the operand of a Concat behind a Concat",
            () => RequireRefused("a.Concat(b).Concat(d as int[]).Count()")),
        ("a cast of a dynamic value is declined as the argument of a step behind a Concat",
            () => RequireDeclined("a.Concat(b).Skip((int)d).Count()")),
        ("a dynamic value is declined as the operand of a Concat behind a Concat",
            () => RequireDeclined("a.Concat(b).Concat(d).Count()")),
        ("a member of a dynamic value is declined as the operand of a Concat behind a Concat",
            () => RequireDeclined("a.Concat(b).Concat(d.Items).Count()")),
        ("a call with as is refused as the operand of a Concat behind a Concat",
            () => RequireRefused("a.Concat(b).Concat(Make() as int[]).Count()")),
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

    private static void RequireRefused(string call, string generic = "", string parameters = "", string where = "")
    {
        var outcome = Read(call, generic, parameters, where);
        Harness.Require(outcome is PlanOutOfScope { Why: Refusal }, call + " was not refused: " + Describe(outcome));
    }

    private static void RequireDeclined(string call)
    {
        var outcome = Read(call);
        Harness.Require(outcome is PlanOutOfScope, call + " was read as a plan");
    }

    private static string Describe(PlanOutcome outcome) =>
        outcome is PlanOutOfScope scope ? scope.Why : "read as a plan";

    private static void RequireArgument(string call, string expected)
    {
        var outcome = Read(call);
        Harness.Require(outcome is PlanRead, call + " was not read as a plan: " + Describe(outcome));
        var texts = ((PlanRead)outcome).Set.Outer.Arguments.OfType<TextArgument>().Select(t => t.Text).ToList();
        Harness.Require(texts[^1] == expected, call + ": the argument of the operand was " + texts[^1]);
    }

    private static void RefusedTypeParameter() =>
        RequireRefused("a.Concat(b).Concat((TList)o).Count()", "<TList>", ", TList list",
            "where TList : IEnumerable<int>");

    private static void NullCast()
    {
        RequireArgument("a.Concat(b).Concat((int[])null!).Count()", "(int[])null!");
    }
}
