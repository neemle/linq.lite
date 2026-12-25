using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IndexOverloadTests
{
    // The answers that do not walk the source forwards; no state behind an index link may hold one.
    private static readonly string[] NotForward = ["FromEnd", "AtEnd", "Indexed", "CheapLength", "Window"];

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

    private const string Operands = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<int, int, bool> p = (x, i) => { Console.WriteLine("where " + x + "@" + i); return x > i; };
        Func<int, int, int> y = (x, i) => { Console.WriteLine("select " + x + "@" + i); return x * 10 + i; };
        var array = new[] { 3, 4 };
        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            foreach (var made in new Func<List<int>?>[]
                { () => new Own(), () => new List<int> { 8 }, () => new List<int>(), () => null })
            {
                T.Write(() => array.Where(p).Concat(made()!).Count());
                T.Write(() => array.Where(p).Concat(made()!).Sum());
                T.Write(() => T.Show(array.Select(y).Concat(made()!).ToList()));
                T.Write(() => array.Where(p).Concat(made()!).Select(y).Last());
                T.Write(() => T.Show(array.Where(p).Concat(made()!).Where(p).ToList()));
                T.Write(() => array.Concat(made()!).Select(y).Sum());
                T.Write(() => made()!.Append(9).Select(y).Max());
                T.Write(() => made()!.Prepend(9).Where(p).First());
                T.Write(() => made()!.Concat(array).Select(y).ElementAt(2));
                T.Write(() => made()!.Where(p).Append(9).Count());
                T.Write(() => T.Show(made()!.Select(y).Prepend(9).ToList()));
                T.Write(() => made()!.Skip(1).Where(p).Concat(made()!).Select(y).Any());
                T.Write(() => array.Concat(made()!).Where(p).Where(x => x > 3).Take(1).Sum());
                T.Write(() => array.Where(p).Concat(made()!).Select(y).Where(x => x > 3).Skip(1).Take(2).Count());
            }

            // A second null, an empty first array, and a list its own lambda changes.
            T.Write(() => array.Where(p).Concat((int[])null!).Count());
            T.Write(() => T.Show(new int[0].Where(p).Append(9).ToList()));
            T.Write(() => T.Show(new int[0].Where(p).Concat(new List<int> { 8 }).ToList()));
            T.Write(() => T.Show(new int[0].Select(y).Append(9).Concat(array).ToList()));
            T.Write(() => T.Show(new int[0].Where(p).Prepend(9).Append(10).ToList()));
            T.Write(() => new int[0].Concat(array).Select(y).Count());
            T.Write(() => array.Concat(new int[0]).Select(y).Count());
            var grown = new List<int> { 1, 2 };
            T.Write(() => grown.Select((x, i) => { grown.Add(x); return x; }).Append(9).Count());
            T.Write(() => array.Select((x, i) => { grown.Add(x); return x; }).Concat(grown).Count());
            T.Write(() => array.Concat(grown).Select((x, i) => { grown.Add(x); return x; }).Count());
        }

        static class T
        {
            public static string Show(List<int> value) => "[" + string.Join(",", value) + "]/" + value.Capacity;

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }

        sealed class Own : List<int>, ICollection<int>, IEnumerable<int>
        {
            public static bool Fail;

            public Own() => AddRange(new[] { 1, 2 });

            int ICollection<int>.Count => Log("Count", base.Count + 1);

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                Log("CopyTo", index);
                for (var at = 0; at < base.Count + 1; at++) array[index + at] = at * 100;
            }

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                Log("GetEnumerator", 0);
                return new List<int> { 50, 60 }.GetEnumerator();
            }

            private static int Log(string name, int value)
            {
                Console.WriteLine(name);
                return Fail ? throw new NotSupportedException(name) : value;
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
    public void AnOperandBehindAnIndexLinkIsReadThroughItsOwnMembersAsSystemLinqReadsIt()
    {
        var result = Parity.Intercepted(Operands);

        Assert.Null(result.Failure);
        Assert.Contains("GetEnumerator", result.Output, StringComparison.Ordinal);
        Assert.All(
            ReportReader.Chains(Harness.Report(Operands).Report),
            chain => Assert.Equal(string.Empty, chain.Reason));
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void AnIndexFormLeadsFromEveryStructuralStateToTheOpaqueOneOverItsClass(RootKind root)
    {
        var start = UnitTable.Start(root);
        var filtered = start.Next(OperatorKind.Where)!.Next(OperatorKind.Skip)!;
        UnitState[] sources =
        [
            start.Next(OperatorKind.Take)!, start.Next(OperatorKind.Select)!.Next(OperatorKind.Take)!, filtered,
            filtered.Next(OperatorKind.Select)!, start.Next(OperatorKind.Append)!, start.Next(OperatorKind.Concat)!,
        ];

        foreach (var source in sources)
        {
            var opaque = source.Next(OperatorKind.SelectIndexed)!;
            var where = opaque.Next(OperatorKind.Where)!;
            var selected = opaque.Next(OperatorKind.Select)!;

            Assert.Equal((UnitKind.OpaqueSequence, source), (opaque.Kind, opaque.Source));
            Assert.Null(opaque.ReferenceClass);
            Assert.Same(opaque, source.Next(OperatorKind.WhereIndexed));
            Assert.Equal((UnitKind.IEnumerableWhere, opaque), (where.Kind, where.Source));
            Assert.Equal((UnitKind.IEnumerableSelect, opaque), (selected.Kind, selected.Source));
            Assert.All([opaque, where, selected], state =>
            {
                Assert.Same(opaque, state.Next(OperatorKind.WhereIndexed));
                Assert.Same(opaque, state.Next(OperatorKind.SelectIndexed));
            });
        }
    }

    [Fact]
    public void EveryChainWithAnIndexFormEqualsSystemLinqWithEveryFaultAtEveryLink()
    {
        var result = Parity.Intercepted(IndexOverloadPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(IndexOverloadPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("a.Append(1).Select((x, i) => x).Append(2).Append(3).Sum()", "Append")]
    [InlineData("a.Append(1).Select((x, i) => x).Append(2).Where(x => x > 0).Sum()", "Where")]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Prepend(1).First()", "First")]
    [InlineData("a.Append(1).Where((x, i) => i > 0).Take(1..3).Count()", "Take")]
    [InlineData("a.Where((x, i) => i > 0).Take(1).Append(1).Count()", "Append")]
    [InlineData("a.Where((x, i) => i > 0).Prepend(1).Skip(1).Append(2).Sum()", "Append")]
    [InlineData("a.Where((x, i) => i > 0).Concat(a).Take(1..2).Count()", "Take")]
    [InlineData("a.Where((x, i) => i > 0).Take(1..3).Append(1).Count()", "Append")]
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
        OperatorKind[] counts = [OperatorKind.Skip, OperatorKind.Take];
        OperatorKind[] wrappers = [OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat];
        Assert.All(counts, op => Assert.Same(opaque, opaque.Next(op)!.Source));
        Assert.All(counts, op => Assert.Same(selected, selected.Next(op)!.Source));
        Assert.All(wrappers, op => Assert.Same(opaque, opaque.Next(op)!.Source));
        Assert.All(wrappers, op => Assert.Same(selected, selected.Next(op)!.Source));
        var states = StatePaths.From(opaque).Keys.Where(state => !state.IsWrapper).ToList();
        var emissions = Emissions(states);
        Assert.Contains("GrownToList", emissions);
        Assert.All(emissions, emission => Assert.DoesNotContain(
            NotForward, part => emission.Contains(part, StringComparison.Ordinal)));

        // Behind an Append, a Prepend or a Concat the parts are walked one after another; nowhere else.
        Assert.All(Emissions(states.Where(state => !state.HasWrapper)), emission => Assert.DoesNotContain(
            "Wrapped", emission, StringComparison.Ordinal));
    }

    private static List<string> Emissions(IEnumerable<UnitState> states) => states
        .SelectMany(state => TerminalForms.Tabled.Select(terminal => state.Answer(terminal)))
        .OfType<TerminalEmission>()
        .Select(emission => emission.ToString())
        .Distinct()
        .ToList();
}
