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
        var thirty = Read(30);
        Harness.Require(thirty is PlanRead, "30 Concat calls were not read: " + (thirty as PlanOutOfScope)?.Why);
        var many = Read(31);
        var refused = many is PlanOutOfScope { Why: var why }
            && why.Contains("this many Concat calls", StringComparison.Ordinal);
        Harness.Require(refused, "31 Concat calls were read, not refused for their number");
    }

    internal static void RunTime()
    {
        var read = Task.Run(() => Read(2000));
        Harness.Require(read.Wait(TimeSpan.FromSeconds(10)), "2000 Concat calls were not refused within 10 seconds");
        Harness.Require(read.Result is PlanOutOfScope, "2000 Concat calls were read as a plan");
    }

    internal static void RunWalkBounded()
    {
        var visited = 0;
        var most = ConcatLimit.Most + 2;
        var options = new ReadOptions(OverriddenText: _ => ++visited > most ? throw new WalkTooLong() : null);
        var outcome = OnLargeStack(() => Read(20000, options));
        Harness.Require(outcome is PlanOutOfScope, "20000 Concat calls were read as a plan");
        Harness.Require(visited <= most,
            $"the walk of a chain of 20000 Concat calls visited {visited} calls, the limit is {ConcatLimit.Most}");
    }

    private sealed class WalkTooLong : Exception;

    internal static void RunLimitStatic()
    {
        var thirty = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + StaticChain(30) + "; }");
        Harness.Require(thirty is PlanRead,
            "30 Concat calls of the static form were not read: " + (thirty as PlanOutOfScope)?.Why);
        var many = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + StaticChain(31) + "; }");
        Harness.Require(RefusedForNumber(many), "31 Concat calls of the static form were not refused for their number");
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

    private static PlanOutcome OnLargeStack(Func<PlanOutcome> read)
    {
        PlanOutcome? outcome = null;
        var thread = new Thread(() => outcome = Stopped(read), 256 * 1024 * 1024);
        thread.Start();
        thread.Join();
        return outcome!;
    }

    private static PlanOutcome Stopped(Func<PlanOutcome> read)
    {
        try { return read(); }
        catch (WalkTooLong) { return new PlanOutOfScope("the walk did not stop at the limit"); }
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
