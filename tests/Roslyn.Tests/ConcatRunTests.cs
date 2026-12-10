using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

internal static class ConcatRunTests
{
    private const string LookAlike = """
        using System.Collections.Generic;
        using System.Linq;
        namespace System.Collections.Generic
        {
            public abstract class EqualityComparer<T>
            {
                public static IEqualityComparer<T> Default => throw new System.Exception();
            }
        }
        public static class C
        {
            public static object M(int[] a, int[] b, int limit) =>
                a.Concat(b).Contains(limit, EqualityComparer<int>.Default);
        }
        """;

    internal static void DefaultComparerLookAlike()
    {
        var compilation = Compilations.Of(LookAlike);
        var call = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.ArgumentList.Arguments.Count == 2);
        var comparer = call.ArgumentList.Arguments[1].Expression;
        Harness.Require(!ConcatOperands.Moves(comparer, compilation.Model),
            "a source-declared EqualityComparer<T> was taken for the default comparer of the framework");
    }

    internal static void RunLimit()
    {
        var below = Read(ConcatLimit.Most - 1);
        Harness.Require(below is PlanRead, "a run below the limit was not read: " + (below as PlanOutOfScope)?.Why);
        var many = Read(ConcatLimit.Most);
        var refused = many is PlanOutOfScope { Why: var why }
            && why.Contains("this many Concat calls", StringComparison.Ordinal);
        Harness.Require(refused, "a run of the limit was read, not refused for its number");
    }

    internal static void RunTime()
    {
        var read = Task.Run(() => Read(2000));
        Harness.Require(read.Wait(TimeSpan.FromSeconds(10)), "2000 Concat calls were not refused within 10 seconds");
        Harness.Require(read.Result is PlanOutOfScope, "2000 Concat calls were read as a plan");
    }

    internal static void RunWalkStopsAtTheLimit()
    {
        var visited = 0;
        var options = new ReadOptions(OverriddenText: _ =>
        {
            visited++;
            return null;
        });

        var outcome = Read(ConcatLimit.Most + 9, options);

        Harness.Require(RefusedForNumber(outcome), "long chain was not refused for its length");
        Harness.Require(visited == ConcatLimit.Most,
            $"visited {visited} Concat calls; expected {ConcatLimit.Most}");
    }

    internal static void RunLimitStatic()
    {
        var below = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + StaticChain(ConcatLimit.Most - 1) + "; }");
        Harness.Require(below is PlanRead,
            "a run of the static form below the limit was not read: " + (below as PlanOutOfScope)?.Why);
        var many = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + StaticChain(ConcatLimit.Most) + "; }");
        Harness.Require(RefusedForNumber(many), "a run of the static form at the limit was not refused for its number");
    }

    internal static void RunLimitNested()
    {
        var inner = "b" + string.Concat(Enumerable.Repeat(".Concat(b)", 40)) + ".Any()";
        var outcome = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + $"a.Concat(b).Where(x => {inner}).Count(); }}");
        Harness.Require(!RefusedForNumber(outcome), "Concat calls inside a lambda counted for the chain around it");
    }

    private static bool RefusedForNumber(PlanOutcome outcome) =>
        outcome is PlanOutOfScope { Why: var why } && why.Contains("this many Concat calls", StringComparison.Ordinal);

    private static string StaticChain(int calls)
    {
        var chain = "a";
        for (var i = 0; i < calls; i++) chain = $"Enumerable.Concat({chain}, b)";
        return $"Enumerable.Count({chain})";
    }

    private static PlanOutcome Read(int calls, ReadOptions? options = null)
    {
        var chain = "a" + string.Concat(Enumerable.Repeat(".Concat(b)", calls)) + ".Count()";
        return ReadChain(
            "using System.Linq; public static class C { public static int M(int[] a, int[] b) => " + chain + "; }",
            options);
    }

    private static PlanOutcome ReadChain(string source, ReadOptions? options = null)
    {
        var compilation = Compilations.Of(source);
        var root = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        return PlanReader.Read(root, compilation.Model, new SiteId(7), options);
    }
}
