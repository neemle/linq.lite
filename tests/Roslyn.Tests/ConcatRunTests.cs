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

    private static PlanOutcome Read(int calls)
    {
        var chain = "a" + string.Concat(Enumerable.Repeat(".Concat(b)", calls)) + ".Count()";
        var compilation = Compilations.Of(
            "using System.Linq; public static class C { public static int M(int[] a, int[] b) => " + chain + "; }");
        var root = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        return PlanReader.Read(root, compilation.Model, new SiteId(7));
    }
}
