using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// One Append or Prepend over T[] or List<T> with Count, Sum or ToList gives what System.Linq gives.
public sealed class WrapperUnitTests
{
    private const string Values = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var values in new[] { Array.Empty<int>(), new[] { 3 }, new[] { 3, -2, 7 } })
        {
            var list = new List<int>(values);
            T.Write(() => values.Append(9).Count());
            T.Write(() => values.Prepend(9).Count());
            T.Write(() => list.Append(9).Count());
            T.Write(() => list.Prepend(9).Count());
            T.Write(() => values.Append(9).Sum());
            T.Write(() => values.Prepend(9).Sum());
            T.Write(() => list.Append(9).Sum());
            T.Write(() => list.Prepend(9).Sum());
            T.Write(() => T.Show(values.Append(9).ToList()));
            T.Write(() => T.Show(values.Prepend(9).ToList()));
            T.Write(() => T.Show(list.Append(9).ToList()));
            T.Write(() => T.Show(list.Prepend(9).ToList()));
        }

        // The item argument runs before the terminal reads the root.
        var grown = new List<int> { 1 };
        T.Write(() => T.Show(grown.Append(T.Add(grown, 2)).ToList()));
        T.Write(() => grown.Prepend(T.Add(grown, 3)).Count());

        var box = new Box(5);
        var boxes = new[] { new Box(1) };
        var boxList = new List<Box> { new Box(2) };
        T.Write(() => ReferenceEquals(boxes.Append(box).ToList()[1], box));
        T.Write(() => ReferenceEquals(boxes.Prepend(box).ToList()[0], box));
        T.Write(() => ReferenceEquals(boxList.Append(box).ToList()[1], box));
        T.Write(() => ReferenceEquals(boxList.Prepend(box).ToList()[0], box));
        T.Write(() => T.Show(boxes.Append(null!).ToList()));
        T.Write(() => boxList.Prepend(null!).Count());
        string?[] words = { "a", null };
        var wordList = new List<string?> { "b" };
        T.Write(() => T.Show(words.Append(null).ToList()));
        T.Write(() => T.Show(words.Prepend("z").ToList()));
        T.Write(() => T.Show(wordList.Prepend(null).ToList()));
        T.Write(() => wordList.Append(null).Count());
        int?[] maybe = { 1, null };
        var maybeList = new List<int?> { 2 };
        T.Write(() => T.Show(maybe.Append(null).ToList()));
        T.Write(() => T.Show(maybeList.Prepend(null).ToList()));
        var tracked = new[] { new Tracked(1) };
        var trackedList = new List<Tracked> { new Tracked(2) };
        T.Write(() => T.Show(tracked.Append(new Tracked(3)).ToList()));
        T.Write(() => trackedList.Prepend(new Tracked(4)).Count());

        // A struct item is a copy made at the link.
        var pair = new Pair(1);
        var pairs = new[] { new Pair(0) };
        var appended = pairs.Append(pair).ToList();
        var prepended = new List<Pair>(pairs).Prepend(pair).ToList();
        pair.Number = 100;
        T.Write(() => T.Show(appended) + T.Show(prepended) + pair.Number);

        object[] covariant = new string[] { "a", "b" };
        T.Write(() => covariant.Append((object)1).Count());
        T.Write(() => T.Show(covariant.Append((object)1).ToList()));
        T.Write(() => T.Show(covariant.Prepend(box).ToList()));
        int[] unsigned = (int[])(object)new uint[] { 1, uint.MaxValue };
        T.Write(() => unsigned.Append(3).Sum());
        T.Write(() => T.Show(unsigned.Prepend(3).ToList()));

        // The checked sum overflows where the reference's does: at an element or at the item, in their order.
        var high = new[] { int.MaxValue, 1 };
        var one = new[] { int.MaxValue };
        var swing = new[] { 1, -1 };
        var highList = new List<int>(high);
        var oneList = new List<int>(one);
        var swingList = new List<int>(swing);
        T.Write(() => high.Append(-5).Sum());
        T.Write(() => high.Prepend(-5).Sum());
        T.Write(() => one.Append(1).Sum());
        T.Write(() => one.Prepend(1).Sum());
        T.Write(() => swing.Append(int.MaxValue).Sum());
        T.Write(() => swing.Prepend(int.MaxValue).Sum());
        T.Write(() => highList.Append(-5).Sum());
        T.Write(() => highList.Prepend(-5).Sum());
        T.Write(() => oneList.Append(1).Sum());
        T.Write(() => oneList.Prepend(1).Sum());
        T.Write(() => swingList.Prepend(int.MaxValue).Sum());

        // A null source raises after the item ran, and the same site then works.
        foreach (var source in new[] { null, new[] { 1 }, null, new[] { 2 } })
        {
            T.Write(() => source!.Append(T.Item(8)).Count());
            T.Write(() => source!.Prepend(T.Item(8)).Sum());
            T.Write(() => T.Show(source!.Append(T.Item(8)).ToList()));
        }

        foreach (var source in new[] { null, new List<int> { 1 }, null, new List<int> { 2 } })
        {
            T.Write(() => source!.Prepend(T.Item(8)).Count());
            T.Write(() => source!.Append(T.Item(8)).Sum());
            T.Write(() => T.Show(source!.Prepend(T.Item(8)).ToList()));
        }

        sealed class Box(int number)
        {
            public override string ToString() => "Box" + number;
        }

        struct Pair(int number)
        {
            public int Number = number;

            public override string ToString() => "Pair" + Number;
        }

        readonly struct Tracked(int number) : IEquatable<Tracked>
        {
            public bool Equals(Tracked other) => throw new InvalidOperationException("compared");

            public override bool Equals(object? other) => throw new InvalidOperationException("compared");

            public override int GetHashCode() => throw new InvalidOperationException("hashed");

            public override string ToString() => "Tracked" + number;
        }

        static class T
        {
            public static int Add(List<int> list, int value)
            {
                list.Add(value);
                return value * 10;
            }

            public static int Item(int value)
            {
                Console.WriteLine("item " + value);
                return value;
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

    // A subclass of List<T> that re-implements the members System.Linq reads through writes every call of them.
    private const string Subclass = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            T.Write(() => T.Own().Append(9).Count());
            T.Write(() => T.Own().Prepend(9).Count());
            T.Write(() => T.Own().Append(9).Sum());
            T.Write(() => T.Own().Prepend(9).Sum());
            T.Write(() => string.Join(",", T.Own().Append(9).ToList()));
            T.Write(() => string.Join(",", T.Own().Prepend(9).ToList()));
        }

        List<int> plain = new Derived { 1, 2 };
        T.Write(() => plain.Append(9).Count());
        T.Write(() => plain.Prepend(9).Sum());
        T.Write(() => string.Join(",", plain.Append(9).ToList()));

        class Derived : List<int>
        {
        }

        class Own : List<int>, ICollection<int>, IEnumerable<int>
        {
            public static bool Fail = false;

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

        static class T
        {
            public static List<int> Own() => new Own { 1, 2 };

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }
        }
        """;

    private const string Release = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        for (var round = 0; round < 3; round++)
        {
            Cases.Items("array count", item => new[] { new object() }.Append(item).Count());
            Cases.Items("array list", item => new[] { new object() }.Prepend(item).ToList().Count);
            Cases.Items("list count", item => new List<object> { 1 }.Prepend(item).Count());
            Cases.Items("list list", item => new List<object> { 1 }.Append(item).ToList().Count);
            Cases.Items("derived count", item => Cases.Derive().Append(item).Count());
            Cases.Array("count", a => a.Append(1).Count());
            Cases.Array("sum", a => a.Prepend(1).Sum());
            Cases.Array("list", a => a.Append(1).ToList().Count);
            Cases.Array("overflow", a => a.Append(int.MaxValue).Sum());
            Cases.List("count", a => a.Prepend(1).Count());
            Cases.List("sum", a => a.Append(1).Sum());
            Cases.List("list", a => a.Prepend(1).ToList().Count);
            Cases.List("overflow", a => a.Prepend(int.MaxValue).Sum());
        }

        sealed class Derived : List<object>
        {
        }

        static class Cases
        {
            public static List<object> Derive() => new Derived { 1 };

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static WeakReference Item(Func<object, int> run)
            {
                var item = new object();
                Write(() => run(item));
                return new WeakReference(item);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static WeakReference Ints(Func<int[], int> run)
            {
                var source = new[] { 1, 2, 3 };
                Write(() => run(source));
                return new WeakReference(source);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static WeakReference Listed(Func<List<int>, int> run)
            {
                var source = new List<int> { 1, 2, 3 };
                Write(() => run(source));
                return new WeakReference(source);
            }

            public static void Items(string name, Func<object, int> run) => Report(name, Item(run));

            public static void Array(string name, Func<int[], int> run) => Report("array " + name, Ints(run));

            public static void List(string name, Func<List<int>, int> run) => Report("list " + name, Listed(run));

            private static void Report(string name, WeakReference held)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Console.WriteLine(name + " kept " + held.IsAlive);
            }

            private static void Write(Func<int> run)
            {
                try { Console.WriteLine(run()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }
        }
        """;

    private const string Generic = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(G.Open(new[] { 1 }, 2));
        Console.WriteLine(G.Open(new List<string> { "a" }, "b"));
        Console.WriteLine(G.Closed<string>(new[] { 1 }));
        Console.WriteLine(new G<int>().Run(new[] { 1 }, 2));
        Console.WriteLine(G.Open(new Grown<string> { "a" }, "b"));
        Console.WriteLine(string.Join(",", G.Listed(new Grown<int> { 1 }, 2)));
        Console.WriteLine(string.Join(",", G.Listed(new List<int> { 1 }, 2)));
        Console.WriteLine(string.Join(",", G.Listed<string?>(new[] { "a" }, null)));

        class Grown<T> : List<T>
        {
        }

        static class G
        {
            public static int Open<T>(T[] items, T item) => items.Append(item).Count();

            public static int Open<T>(List<T> items, T item) => items.Prepend(item).ToList().Count;

            public static List<T> Listed<T>(List<T> items, T item) => items.Append(item).ToList();

            public static List<T> Listed<T>(T[] items, T item) => items.Append(item).ToList();

            public static int Closed<T>(int[] items) => items.Append(2).Sum();
        }

        class G<T>
        {
            public int Run(T[] items, T item) => items.Prepend(item).Count();
        }
        """;

    private static readonly OperatorKind[] Items = [OperatorKind.Append, OperatorKind.Prepend];

    [Theory]
    [InlineData(Values)]
    [InlineData(Subclass)]
    [InlineData(Release)]
    public void AWrappedRootGivesWhatSystemLinqGives(string program)
    {
        var result = Parity.Intercepted(program);

        Assert.All(
            ReportReader.Chains(Harness.Report(program).Report).Where(chain => IsWrapped(chain.Chain)),
            chain => Assert.Equal(string.Empty, chain.Reason));
        Assert.NotEmpty(result.Output);
    }

    private static bool IsWrapped(string chain) => chain.StartsWith("Append.", StringComparison.Ordinal)
        || chain.StartsWith("Prepend.", StringComparison.Ordinal);

    [Fact]
    public void NoSourceAndNoItemIsKeptAfterAnAnswerOrARaise()
    {
        var result = Harness.Run(Release);

        Assert.Contains("kept False", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("kept True", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGenericSiteAndAClosedChainInAGenericMethodAreIntercepted()
    {
        Parity.Intercepted(Generic);

        var chains = ReportReader.Chains(Harness.Report(Generic).Report)
            .Select(chain => chain.Chain + ":" + chain.Reason + ":" + chain.Link);

        Assert.Equal(
            [
                "Append.Count::",
                "Append.Sum::",
                "Append.ToList::",
                "Append.ToList::",
                "Prepend.Count::",
                "Prepend.ToList::",
            ],
            chains.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(RootKind.Array, OperatorKind.Append)]
    [InlineData(RootKind.Array, OperatorKind.Prepend)]
    [InlineData(RootKind.List, OperatorKind.Append)]
    [InlineData(RootKind.List, OperatorKind.Prepend)]
    public void EveryTerminalIsAnsweredAndNoCountLinkStandsAfter(RootKind root, OperatorKind wrapper)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            var fold = UnitTable.Fold(root, [wrapper], terminal);

            Assert.Equal((true, -1), (fold.Accepted, fold.FailingLink));
        }

        foreach (var other in Unlinked)
        {
            var indexed = OperatorTraits.Indexed(other);
            Assert.Equal(
                indexed ? -1 : 1, UnitTable.Fold(root, [wrapper, other], TerminalKind.Count).FailingLink);
            Assert.Equal(
                indexed ? -1 : 2,
                UnitTable.Fold(root, [wrapper, OperatorKind.Where, other], TerminalKind.Count).FailingLink);
            Assert.Equal(
                indexed ? -1 : 2,
                UnitTable.Fold(root, [wrapper, OperatorKind.Select, other], TerminalKind.Count).FailingLink);
        }

        var many = UnitTable.Start(root).Next(wrapper)!.Next(OperatorKind.Append)!;
        Assert.Equal("AppendPrependN[" + root + "Root]", many.Name);
        Assert.All(Items, item => Assert.Same(many, many.Next(item)));
        var joined = many.Next(OperatorKind.Concat)!;
        Assert.Equal(("Concat2[" + many.Name + "]", UnitTable.Start(root)), (joined.Name, joined.Root));
        Assert.All(
            Enum.GetValues<TerminalKind>(),
            terminal => Assert.NotNull(many.Answer(terminal)));

        foreach (var first in new[] { OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip, OperatorKind.Take })
        {
            Assert.True(UnitTable.Fold(root, [first, wrapper], TerminalKind.Count).Accepted);
        }
    }

    private static readonly OperatorKind[] Unlinked =
        [OperatorKind.Skip, OperatorKind.Take, OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];
}
