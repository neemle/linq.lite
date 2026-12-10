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

    internal static void LongRunsAreRead()
    {
        foreach (var calls in new[] { ChainWarning.PlainFrom - 1, ChainWarning.PlainFrom, 3 * ChainWarning.PlainFrom })
        {
            var outcome = Read(calls);
            var why = (outcome as PlanOutOfScope)?.Why;
            Harness.Require(outcome is PlanRead, $"a run of {calls} calls was not read: {why}");
        }
    }

    internal static void RunTime()
    {
        var read = Task.Run(() => Read(2000));
        Harness.Require(read.Wait(TimeSpan.FromSeconds(10)), "2000 Concat calls were not read within 10 seconds");
        Harness.Require(read.Result is PlanRead, "2000 Concat calls were not read as a plan");
    }

    internal static void LongStaticRunIsRead()
    {
        var outcome = ReadChain("using System.Linq; public static class C { public static int M(int[] a, int[] b) => "
            + StaticChain(3 * ChainWarning.PlainFrom) + "; }");
        var why = (outcome as PlanOutOfScope)?.Why;
        Harness.Require(outcome is PlanRead, $"a run of the static form was not read: {why}");
    }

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
