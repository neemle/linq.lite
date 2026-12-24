using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IndexOverloadTests
{
    // The answers that do not walk the source forwards; no state behind an index link may hold one.
    private static readonly string[] NotForward = ["FromEnd", "AtEnd", "Indexed", "CheapLength", "Window", "Wrapped"];

    private const string Reread = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<int, int, bool> p = (x, i) => { Console.WriteLine("where " + x + "@" + i); return x > i; };
        Func<int, int, int> y = (x, i) => { Console.WriteLine("select " + x + "@" + i); return x * 10 + i; };
        Func<int, int> s = x => { Console.WriteLine("then " + x); return x + 1; };
        Func<int, bool> w = x => x % 2 == 0;

        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            foreach (var made in new Func<List<int>?>[] { () => new Own(), () => new Plain { 3, 4 },
                () => new List<int> { 3, 4 }, () => null })
            {
                T.Write(() => made()!.Where(p).Count());
                T.Write(() => made()!.Select(y).Sum());
                T.Write(() => made()!.Where(p).Select(s).First());
                T.Write(() => string.Join(",", made()!.Select(y).Where(w).ToList()));
                T.Write(() => made()!.Select(y).Select(s).Last());
                T.Write(() => made()!.Where(p).Where(w).Select(s).Max());
                T.Write(() => made()!.Where(p).Aggregate(0, (t, x) => t + x, t => t + 1));
                T.Write(() => G.Filtered(made()!, p, w));
                T.Write(() => G.Chained(made()!, p, s));
                T.Write(() => G.Held(made()!, y, w, s));
                T.Write(() => G.Converted(made()!, p, w, s));

                // A count behind the index link: the call site enters stage 0 and hands the items on.
                T.Write(() => made()!.Where(p).Where(w).Take(1).Count());
                T.Write(() => made()!.Where(p).Where(w).Skip(1).Sum());
                T.Write(() => string.Join(",", made()!.Select(y).Where(w).Select(s).Skip(1).ToList()));
                T.Write(() => made()!.Where(p).Where(w).Take(0).Select(s).First());
                T.Write(() => G.Taken(made()!, p, w));
                T.Write(() => G.Windowed(made()!, y, w, s));
            }

            // Typed as the list it derives from: the run-time type decides at the link.
            Func<List<int>> own = () => new Own();
            T.Write(() => own().Where((Func<int, int, bool>)null!).Count());
            T.Write(() => own().Select(y).Where((Func<int, bool>)null!).Count());
            T.Write(() => own().Where(p).Where((Func<int, bool>)null!).Take(1).Count());
        }

        static class G
        {
            public static int Filtered<T>(List<T> a, Func<T, int, bool> p, Func<T, bool> w) =>
                a.Where(p).Where(w).Count();

            public static int Chained<T>(List<T> a, Func<T, int, bool> p, Func<T, T> s) => a.Where(p).Select(s).Count();

            public static int Held<T>(List<T> a, Func<T, int, T> y, Func<T, bool> w, Func<T, T> s) =>
                a.Select(y).Where(w).Select(s).Count();

            public static int Converted<T>(List<T> a, Func<T, int, bool> p, Func<T, bool> w, Func<T, T> s) =>
                a.Where(p).Where(w).Select(s).Count();

            public static int Taken<T>(List<T> a, Func<T, int, bool> p, Func<T, bool> w) =>
                a.Where(p).Where(w).Take(1).Count();

            public static int Windowed<T>(List<T> a, Func<T, int, T> y, Func<T, bool> w, Func<T, T> s) =>
                a.Select(y).Where(w).Select(s).Take(1).Count();
        }

        static class T
        {
            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }

        sealed class Plain : List<int>
        {
        }

        // Its interface enumerator is not the one of the list it derives from.
        sealed class Own : List<int>, IEnumerable<int>
        {
            public static bool Fail = false;

            public Own() => Add(100);

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                Console.WriteLine("enumerator");
                try
                {
                    yield return 5;
                    yield return 6;
                    if (Fail) throw new NotSupportedException("walk");
                    yield return 7;
                }
                finally
                {
                    Console.WriteLine("disposed");
                }
            }
        }
        """;

    [Fact]
    public void AListThatReimplementsItsEnumeratorIsReadThroughItBehindAnIndexLinkAsSystemLinqReadsIt()
    {
        var result = Parity.Intercepted(Reread);

        Assert.Null(result.Failure);
        Assert.Contains("disposed", result.Output, StringComparison.Ordinal);
        var chains = ReportReader.Chains(Harness.Report(Reread).Report).ToList();
        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    [Fact]
    public void EveryChainWithAnIndexFormEqualsSystemLinqWithEveryFaultAtEveryLink()
    {
        var result = Parity.Intercepted(IndexOverloadPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(IndexOverloadPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("a.Select((x, i) => x).Take(1).Where((x, i) => i > 0).Count()", "Where")]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Count()", "Where")]
    [InlineData("a.Select(x => x).Take(1).Select((x, i) => x).Sum()", "Select")]
    [InlineData("a.Append(1).Select((x, i) => x).Sum()", "Select")]
    [InlineData("a.Where((x, i) => i > 0).Select(x => x).Skip(1).Select((x, i) => x).Count()", "Select")]
    [InlineData("a.Where((x, i) => i > 0).Take(1).Append(1).Count()", "Append")]
    [InlineData("a.Where((x, i) => i > 0).Prepend(1).Skip(1).Append(2).Sum()", "Append")]
    [InlineData("a.Where((x, i) => i > 0).Concat(a).Take(1..2).Count()", "Take")]
    [InlineData("a.Where((x, i) => i > 0).Take(1..3).Append(1).Count()", "Take")]
    public void ALinkTheTableDoesNotHoldBesideAnIndexFormRefusesTheChain(string chain, string link)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(" + chain + ");");

        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("LinkOutsideUnitTable", link), (refused.Reason, refused.Link));
        Parity.Untouched(source);
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void BehindAnIndexLinkTheTableHoldsOnlyAnswersThatWalkForwards(RootKind root)
    {
        var opaque = UnitTable.Start(root).Next(OperatorKind.WhereIndexed)!;

        Assert.Same(opaque, UnitTable.Start(root).Next(OperatorKind.SelectIndexed));
        var selected = opaque.Next(OperatorKind.Select)!;
        Assert.Equal("IEnumerableSelectIterator", selected.ReferenceClass);
        Assert.Same(selected, selected.Next(OperatorKind.Select));
        Assert.Same(opaque, selected.Next(OperatorKind.WhereIndexed));
        Assert.Same(opaque, selected.Next(OperatorKind.SelectIndexed));
        OperatorKind[] refused = [OperatorKind.TakeRange];
        Assert.All(refused, op => Assert.Null(opaque.Next(op)));
        Assert.All(refused, op => Assert.Null(selected.Next(op)));
        var emissions = StatePaths.From(opaque).Keys
            .Where(state => !state.IsWrapper)
            .SelectMany(state => Enum.GetValues<TerminalKind>().Select(terminal => state.Answer(terminal)))
            .Select(emission => emission!.Value.ToString())
            .Distinct()
            .ToList();
        Assert.Contains("GrownToList", emissions);
        Assert.All(emissions, emission => Assert.DoesNotContain(
            NotForward, part => emission.Contains(part, StringComparison.Ordinal)));
    }
}
