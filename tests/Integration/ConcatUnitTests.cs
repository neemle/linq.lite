using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// One Concat of a T[] or List<T> with a second one, with Count, Sum or ToList, gives what System.Linq gives.
public sealed class ConcatUnitTests
{
    private const string Tools = """

        static class T
        {
            public static int[] Operand(int[] value)
            {
                Console.WriteLine("operand");
                return value;
            }

            public static int[] Fail() => throw new InvalidOperationException("operand");

            public static List<int> Grown(List<int> list, int value)
            {
                list.Add(value);
                return new List<int> { value * 10 };
            }

            public static List<int> Itself(List<int> list, int value)
            {
                list.Add(value);
                return list;
            }

            public static string Show<TValue>(IEnumerable<TValue> values) =>
                "[" + string.Join(",", values.Select(value => value?.ToString() ?? "null")) + "]";

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    private const string Values = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var head in new[] { Array.Empty<int>(), new[] { 3 }, new[] { 3, -2, 7 } })
        {
            foreach (var tail in new[] { Array.Empty<int>(), new[] { 5 }, new[] { 9, 0, 4 } })
            {
                var headList = new List<int>(head);
                var tailList = new List<int>(tail);
                T.Write(() => head.Concat(tail).Count());
                T.Write(() => head.Concat(tailList).Count());
                T.Write(() => headList.Concat(tail).Count());
                T.Write(() => headList.Concat(tailList).Count());
                T.Write(() => head.Concat(tail).Sum());
                T.Write(() => head.Concat(tailList).Sum());
                T.Write(() => headList.Concat(tail).Sum());
                T.Write(() => headList.Concat(tailList).Sum());
                T.Write(() => T.Show(head.Concat(tail).ToList()));
                T.Write(() => T.Show(head.Concat(tailList).ToList()));
                T.Write(() => T.Show(headList.Concat(tail).ToList()));
                T.Write(() => T.Show(headList.Concat(tailList).ToList()));
            }
        }

        var twice = new[] { 1, 2 };
        var twiceList = new List<int> { 4, 5 };
        T.Write(() => twice.Concat(twice).Count() + " " + twiceList.Concat(twiceList).Count());
        T.Write(() => twice.Concat(twice).Sum() + " " + twiceList.Concat(twiceList).Sum());
        T.Write(() => T.Show(twice.Concat(twice).ToList()) + T.Show(twiceList.Concat(twiceList).ToList()));

        var grown = new List<int> { 1 };
        T.Write(() => T.Show(grown.Concat(T.Grown(grown, 2)).ToList()));
        T.Write(() => grown.Concat(T.Grown(grown, 3)).Count());
        T.Write(() => grown.Concat(T.Itself(grown, 4)).Sum());
        T.Write(() => T.Show(new[] { 7 }.Concat(T.Itself(grown, 5)).ToList()));

        int[] none = null!;
        List<int> noList = null!;
        foreach (var source in new[] { null, new[] { 1 }, null, new[] { 2 } })
        {
            T.Write(() => source!.Concat(T.Operand(new[] { 8 })).Count());
            T.Write(() => source!.Concat(T.Operand(none)).Sum());
            T.Write(() => T.Show(source!.Concat(T.Operand(new[] { 6 })).ToList()));
        }

        foreach (var source in new[] { null, new List<int> { 1 }, null, new List<int> { 2 } })
        {
            T.Write(() => source!.Concat(noList).Count());
            T.Write(() => source!.Concat(new List<int> { 8 }).Sum());
            T.Write(() => T.Show(source!.Concat(none).ToList()));
        }

        var one = new[] { 1 };
        var oneList = new List<int> { 1 };
        T.Write(() => one.Concat(none).Count());
        T.Write(() => one.Concat(noList).Sum());
        T.Write(() => T.Show(oneList.Concat(noList).ToList()));
        T.Write(() => none.Concat(none).Count());
        T.Write(() => noList.Concat(noList).Sum());
        T.Write(() => T.Show(none.Concat(noList).ToList()));
        T.Write(() => noList.Concat(one).Count());
        T.Write(() => none.Concat(oneList).Sum());
        T.Write(() => one.Concat(T.Fail()).Count());
        T.Write(() => none.Concat(T.Fail()).Count());

        var box = new Box(5);
        var boxes = new[] { box, null! };
        var boxList = new List<Box> { new Box(2) };
        T.Write(() => boxes.Concat(boxList).Count());
        T.Write(() => T.Show(boxes.Concat(boxList).ToList()));
        T.Write(() => ReferenceEquals(boxes.Concat(boxes).ToList()[2], box));
        T.Write(() => ReferenceEquals(boxList.Concat(boxes).ToList()[1], box));
        string?[] words = { "a", null };
        var wordList = new List<string?> { null, "b" };
        T.Write(() => T.Show(words.Concat(wordList).ToList()));
        T.Write(() => T.Show(wordList.Concat(words).ToList()));
        int?[] maybe = { 1, null };
        var maybeList = new List<int?> { null, 2 };
        T.Write(() => T.Show(maybe.Concat(maybeList).ToList()));
        T.Write(() => maybeList.Concat(maybe).Count());
        var pairs = new[] { new Pair(1) };
        T.Write(() => T.Show(pairs.Concat(new List<Pair> { new Pair(2) }).ToList()));
        var tracked = new[] { new Tracked(1) };
        T.Write(() => T.Show(tracked.Concat(tracked).ToList()) + tracked.Concat(tracked).Count());

        object[] covariant = new string[] { "a", "b" };
        T.Write(() => covariant.Concat(new object[] { 1 }).Count());
        T.Write(() => T.Show(covariant.Concat(new object[] { 1 }).ToList()));
        T.Write(() => T.Show(new object[] { 1 }.Concat(covariant).ToList()));
        T.Write(() => T.Show(covariant.Concat(new List<object> { box }).ToList()));
        T.Write(() => T.Show(new List<object> { box }.Concat(covariant).ToList()));
        int[] unsigned = (int[])(object)new uint[] { 1, uint.MaxValue };
        T.Write(() => unsigned.Concat(unsigned).Sum());
        T.Write(() => T.Show(unsigned.Concat(oneList).ToList()));

        var high = new[] { int.MaxValue };
        var highList = new List<int> { int.MaxValue };
        var back = new[] { int.MaxValue, 1, -5 };
        var swing = new[] { 1, -1 };
        T.Write(() => high.Concat(oneList).Sum());
        T.Write(() => one.Concat(highList).Sum());
        T.Write(() => highList.Concat(one).Sum());
        T.Write(() => oneList.Concat(high).Sum());
        T.Write(() => back.Concat(swing).Sum());
        T.Write(() => swing.Concat(back).Sum());
        T.Write(() => swing.Concat(high).Sum());

        // Over an empty array System.Linq sums the other operand by vectors, which overflows on other inputs.
        var sumsByVectors = new int[32];
        sumsByVectors[1] = int.MaxValue;
        sumsByVectors[2] = 1;
        sumsByVectors[8] = -5;
        var sumsOneByOne = new int[32];
        sumsOneByOne[0] = int.MaxValue;
        sumsOneByOne[1] = -5;
        sumsOneByOne[8] = 1;
        foreach (var big in new[] { sumsByVectors, sumsOneByOne })
        {
            var bigList = new List<int>(big);
            T.Write(() => Array.Empty<int>().Concat(big).Sum());
            T.Write(() => big.Concat(Array.Empty<int>()).Sum());
            T.Write(() => Array.Empty<int>().Concat(bigList).Sum());
            T.Write(() => bigList.Concat(Array.Empty<int>()).Sum());
        }

        sealed class Box(int number)
        {
            public override string ToString() => "Box" + number;
        }

        struct Pair(int number)
        {
            public override string ToString() => "Pair" + number;
        }

        readonly struct Tracked(int number) : IEquatable<Tracked>
        {
            public bool Equals(Tracked other) => throw new InvalidOperationException("compared");

            public override bool Equals(object? other) => throw new InvalidOperationException("compared");

            public override int GetHashCode() => throw new InvalidOperationException("hashed");

            public override string ToString() => "Tracked" + number;
        }
        """ + Tools;

    private const string Subclass = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        var tail = new[] { 7 };
        var tailList = new List<int> { 7 };
        int[] none = null!;
        List<int> noList = null!;
        foreach (var fail in new[] { false, true })
        {
            foreach (var other in new[] { Array.Empty<int>(), tail })
            {
                Own.Fail = fail;
                T.Write(() => Own.Made().Concat(other).Count());
                T.Write(() => other.Concat(Own.Made()).Count());
                T.Write(() => tailList.Concat(Own.Made()).Count());
                T.Write(() => Own.Made().Concat(Own.Made()).Count());
                T.Write(() => Own.Made().Concat(other).Sum());
                T.Write(() => other.Concat(Own.Made()).Sum());
                T.Write(() => Own.Made().Concat(Own.Made()).Sum());
                T.Write(() => string.Join(",", Own.Made().Concat(other).ToList()));
                T.Write(() => string.Join(",", other.Concat(Own.Made()).ToList()));
                T.Write(() => string.Join(",", tailList.Concat(Own.Made()).ToList()));
                T.Write(() => string.Join(",", Own.Made().Concat(Own.Made()).ToList()));
            }
        }

        Own.Fail = false;
        T.Write(() => none.Concat(Own.Made()).Count());
        T.Write(() => Own.Made().Concat(noList).Count());
        T.Write(() => noList.Concat(Own.Made()).Sum());
        T.Write(() => string.Join(",", Own.Made().Concat(none).ToList()));

        List<int> plain = new Derived { 1, 2 };
        T.Write(() => plain.Concat(plain).Count());
        T.Write(() => tail.Concat(plain).Sum());
        T.Write(() => string.Join(",", plain.Concat(tail).ToList()));

        class Derived : List<int>
        {
        }

        class Own : List<int>, ICollection<int>, IEnumerable<int>
        {
            public static bool Fail = false;

            public static List<int> Made() => new Own { 1, 2 };

            int ICollection<int>.Count => Log("Count", base.Count + 1);

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                Log("CopyTo", index);
                for (var at = 0; at < base.Count + 1; at++)
                {
                    array[index + at] = at * 100;
                }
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
        """ + Tools;

    private const string Release = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        for (var round = 0; round < 3; round++)
        {
            Cases.Objects("array array count", (a, b) => a.Concat(b).Count());
            Cases.Objects("array array list", (a, b) => a.Concat(b).ToList().Count);
            Cases.ArrayList("array list count", (a, b) => a.Concat(b).Count());
            Cases.ListArray("list array list", (a, b) => a.Concat(b).ToList().Count);
            Cases.Lists("list list count", (a, b) => a.Concat(b).Count());
            Cases.Lists("list list list", (a, b) => a.Concat(b).ToList().Count);
            Cases.Ints("sum", (a, b) => a.Concat(b).Sum());
            Cases.Ints("overflow", (a, b) => { a[0] = int.MaxValue; return a.Concat(b).Sum(); });
        }

        static class Cases
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            private static WeakReference[] Run<TFirst, TSecond>(
                Func<TFirst> first, Func<TSecond> second, Func<TFirst, TSecond, int> run)
                where TFirst : class
                where TSecond : class
            {
                var a = first();
                var b = second();
                try { Console.WriteLine(run(a, b)); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                return [new WeakReference(a), new WeakReference(b)];
            }

            public static void Objects(string name, Func<object[], object[], int> run) =>
                Report(name, Run(() => new[] { new object() }, () => new[] { new object() }, run));

            public static void ArrayList(string name, Func<object[], List<object>, int> run) =>
                Report(name, Run(() => new[] { new object() }, () => new List<object> { 2 }, run));

            public static void ListArray(string name, Func<List<object>, object[], int> run) =>
                Report(name, Run(() => new List<object> { 1 }, () => new[] { new object() }, run));

            public static void Lists(string name, Func<List<object>, List<object>, int> run) =>
                Report(name, Run(() => new List<object> { 1 }, () => new List<object> { 2 }, run));

            public static void Ints(string name, Func<int[], List<int>, int> run) =>
                Report(name, Run(() => new[] { 1, 2 }, () => new List<int> { 3 }, run));

            private static void Report(string name, WeakReference[] held)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Console.WriteLine(name + " kept " + (held[0].IsAlive || held[1].IsAlive));
            }
        }
        """;

    private const string Sites = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(G.Open(new[] { 1 }));
        Console.WriteLine(G.Open(new List<string> { "a" }));
        Console.WriteLine(G.Closed<string>(new[] { 1 }));
        Console.WriteLine(new[] { 1 }.Concat(new Derived { 2 }).Count());

        static class G
        {
            public static int Open<T>(T[] items) => items.Concat(items).Count();

            public static int Open<T>(List<T> items) => items.Concat(items).ToList().Count;

            public static int Closed<T>(int[] items) => items.Concat(items).Sum();
        }

        class Derived : List<int>
        {
        }
        """;

    [Theory]
    [InlineData(Values)]
    [InlineData(Subclass)]
    [InlineData(Release)]
    public void AConcatenatedRootGivesWhatSystemLinqGives(string program)
    {
        var result = Parity.Intercepted(program);

        var chains = ReportReader.Chains(Harness.Report(program).Report)
            .Where(chain => chain.Chain.StartsWith("Concat.", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
        Assert.NotEmpty(result.Output);
    }

    [Fact]
    public void NoOperandIsKeptAfterAnAnswerOrARaise()
    {
        var result = Harness.Run(Release);

        Assert.Contains("kept False", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("kept True", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGenericSiteAndASubclassOperandAreIntercepted()
    {
        Parity.Intercepted(Sites);

        var chains = ReportReader.Chains(Harness.Report(Sites).Report)
            .Select(chain => chain.Chain + ":" + chain.Reason + ":" + chain.Link);

        Assert.Equal(
            [
                "Concat.Count::",
                "Concat.Count::",
                "Concat.Sum::",
                "Concat.ToList::",
            ],
            chains.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void EveryTerminalIsAnsweredAndACountOrAnIndexLinkStandsAfter(RootKind root)
    {
        foreach (var terminal in TerminalForms.Tabled)
        {
            var fold = UnitTable.Fold(root, [OperatorKind.Concat], terminal);

            Assert.Equal((true, -1), (fold.Accepted, fold.FailingLink));
        }

        OperatorKind[] held =
            [OperatorKind.Skip, OperatorKind.Take, OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];
        foreach (var other in held)
        {
            var fold = UnitTable.Fold(root, [OperatorKind.Concat, other], TerminalKind.Count);

            Assert.Equal((true, -1), (fold.Accepted, fold.FailingLink));
            if (!OperatorTraits.Indexed(other))
            {
                Assert.Equal(
                    (UnitKind.IEnumerableSkipTake, UnitKind.Concat2), (fold.State!.Kind, fold.State.Source!.Kind));
            }
        }

        // A wrapper and a range do not meet in one chain.
        foreach (var first in Enum.GetValues<OperatorKind>().Where(LaterOperators.First))
        {
            var fold = UnitTable.Fold(root, [first, OperatorKind.Concat], TerminalKind.Count);

            Assert.Equal(first != OperatorKind.TakeRange, fold.Accepted);
        }

        var one = UnitTable.Start(root).Next(OperatorKind.Concat)!;
        var many = one.Next(OperatorKind.Concat)!;
        Assert.Equal(("Concat2[" + root + "Root]", "ConcatN[" + root + "Root]"), (one.Name, many.Name));
        Assert.Same(many, many.Next(OperatorKind.Concat));
        Assert.Equal("AppendPrepend1(appending=1)[" + many.Name + "]", many.Next(OperatorKind.Append)!.Name);
        Assert.Equal("AppendPrepend1(appending=0)[" + one.Name + "]", one.Next(OperatorKind.Prepend)!.Name);
        Assert.All(
            TerminalForms.Tabled,
            terminal => Assert.NotNull(many.Answer(terminal)));
    }

    [Theory]
    [InlineData(RootKind.Array, RootKind.Array, 0)]
    [InlineData(RootKind.Array, RootKind.List, 1)]
    [InlineData(RootKind.List, RootKind.Array, 1)]
    [InlineData(RootKind.List, RootKind.List, 2)]
    public void TheLinkNamesFirstAndSecondAndTestsOnlyAListOperand(RootKind root, RootKind operand, int tests)
    {
        var methods = Methods(Plan(root, operand, TerminalKind.Count, "int"));
        var intercepted = methods.Single(method => method.Identifier.Text == "Concat0_0");
        var shared = methods.Single(method => method.Identifier.Text == "Concat0");
        var body = shared.Body!.Statements.Select(statement => statement.ToString()).ToList();

        Assert.Equal(
            ["IEnumerable<int> first", "IEnumerable<int> second"],
            intercepted.ParameterList.Parameters.Select(one => one.Type + " " + one.Identifier.Text));
        Assert.Equal(tests, intercepted.Body!.ToString().Split("GetType()").Length - 1);
        var first = body.FindIndex(text => text.Contains("\"first\"", StringComparison.Ordinal));
        var second = body.FindIndex(text => text.Contains("\"second\"", StringComparison.Ordinal));
        Assert.Equal(
            new[] { root, operand }.Count(kind => kind == RootKind.Array),
            intercepted.Body!.ToString().Split(".Length == 0").Length - 1);
        var taken = body.FindIndex(text => text.Contains("chain =", StringComparison.Ordinal));
        Assert.True(first >= 0 && first < second && second < taken, shared.Body.ToString());
        var stored = Assert.Single(shared.Body.DescendantNodes().OfType<AssignmentExpressionSyntax>(),
            assignment => assignment.Left.ToString().EndsWith("_concat0", StringComparison.Ordinal));
        var cast = Assert.IsType<CastExpressionSyntax>(stored.Right);
        Assert.Equal("second", cast.Expression.ToString());
    }

    [Theory]
    [InlineData(RootKind.Array, RootKind.List)]
    [InlineData(RootKind.List, RootKind.Array)]
    public void TheCountIsChecked(RootKind root, RootKind operand)
    {
        foreach (var terminal in new[] { TerminalKind.Count, TerminalKind.ToList })
        {
            var result = terminal == TerminalKind.Count ? "int" : "global::System.Collections.Generic.List<int>";
            var method = Methods(Plan(root, operand, terminal, result))
                .Single(one => one.Identifier.Text == terminal + "1");

            var checkedSum = Assert.Single(method.Body!.DescendantNodes().OfType<CheckedExpressionSyntax>());
            Assert.Equal("checked", checkedSum.Keyword.Text);
        }
    }

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render()).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];

    private static ChainPlan Plan(RootKind root, RootKind operand, TerminalKind terminal, string result)
    {
        var type = operand == RootKind.List ? "global::System.Collections.Generic.List<int>" : "int[]";
        var link = new Stage(
            OperatorKind.Concat, ArgumentKind.Sequence, type, "int", EmitterPlans.At(0), operand);
        return new ChainPlan(root, "int", [link], new Terminal(terminal, result, EmitterPlans.At(1), []), []);
    }
}
