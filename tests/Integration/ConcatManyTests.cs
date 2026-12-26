using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// Several Concat links over T[] and List<T> give what System.Linq gives, at every link the operands can fail at.
public sealed class ConcatManyTests
{
    private const string Head = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;


        """;

    private const string Tools = """


        static class T
        {
            public static List<int> Grown(List<int> list, int value)
            {
                list.Add(value);
                return new List<int> { value * 10 };
            }

            public static int[] Named(string name, int[] value)
            {
                Console.WriteLine(name);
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
        """;

    private const string Values = """
        foreach (var a in new[] { Array.Empty<int>(), new[] { 3, -2 } })
        {
            foreach (var b in new[] { Array.Empty<int>(), new[] { 5 } })
            {
                foreach (var c in new[] { Array.Empty<int>(), new[] { 9, 0, 4 } })
                {
                    var l = new List<int>(a);
                    var m = new List<int>(b);
                    var n = new List<int>(c);
                    T.Write(() => a.Concat(b).Concat(c).Count() + " " + l.Concat(m).Concat(n).Count());
                    T.Write(() => a.Concat(m).Concat(c).Sum() + " " + l.Concat(b).Concat(n).Sum());
                    T.Write(() => T.Show(a.Concat(b).Concat(n).ToList()) + T.Show(l.Concat(m).Concat(c).ToList()));
                    T.Write(() => a.Concat(b).Concat(n).Concat(c).Count());
                    T.Write(() => l.Concat(b).Concat(n).Concat(c).Concat(m).Sum());
                    T.Write(() => T.Show(a.Concat(m).Concat(n).Concat(b).Concat(c).ToList()));
                    T.Write(() => T.Show(l.Concat(l).Concat(l).Concat(a).ToList()));
                }
            }
        }

        string?[] words = { "a", null };
        var wordList = new List<string?> { null, "b" };
        T.Write(() => T.Show(words.Concat(wordList).Concat(words).ToList()));
        decimal[] prices = { 1.5m };
        T.Write(() => T.Show(prices.Concat(prices).Concat(new List<decimal> { 2m }).ToList()));
        object[] covariant = new string[] { "a" };
        T.Write(() => T.Show(covariant.Concat(new object[] { 1 }).Concat(covariant).ToList()));

        var high = new[] { int.MaxValue };
        T.Write(() => high.Concat(new[] { -1 }).Concat(new[] { 2 }).Sum());
        T.Write(() => new[] { 1 }.Concat(high).Concat(new[] { -5 }).Sum());
        """;

    // An argument runs once, in call order, and a terminal reads every operand as the later arguments left it.
    private const string Moments = """
        var grown = new List<int> { 1 };
        var other = new[] { 7 };
        T.Write(() => T.Show(other.Concat(grown).Concat(T.Grown(grown, 2)).ToList()));
        T.Write(() => other.Concat(grown).Concat(T.Grown(grown, 3)).Concat(T.Grown(grown, 4)).Count());
        T.Write(() => grown.Concat(other).Concat(T.Grown(grown, 5)).Sum());

        int[] none = null!;
        List<int> noList = null!;
        foreach (var operand in new[] { none, new[] { 6 }, none, new[] { 8 } })
        {
            T.Write(() => other.Concat(T.Named("b", operand)).Concat(T.Named("c", other)).Count());
            T.Write(() => other.Concat(T.Named("b", other)).Concat(T.Named("c", operand)).Sum());
            T.Write(() => T.Show(
                other.Concat(other).Concat(T.Named("c", operand)).Concat(T.Named("d", other)).ToList()));
            T.Write(() => none.Concat(T.Named("b", operand)).Concat(T.Named("c", operand)).Count());
        }

        foreach (var operand in new[] { noList, new List<int> { 6 } })
        {
            T.Write(() => other.Concat(operand).Concat(other).Count());
            T.Write(() => grown.Concat(other).Concat(operand).Sum());
            T.Write(() => T.Show(grown.Concat(grown).Concat(other).Concat(operand).ToList()));
        }

        T.Write(() => Nested(2));
        for (var round = 0; round < 3; round++)
        {
            T.Write(() => other.Concat(new[] { round }).Concat(new List<int> { round, round }).Sum());
        }

        int Nested(int depth) => other.Concat(new[] { depth })
            .Concat(new[] { depth == 0 ? 0 : Nested(depth - 1) })
            .Concat(new List<int> { depth == 0 ? 0 : Nested(depth - 1) })
            .Sum();
        """;

    private const string Subclass = """
        var tail = new[] { 7 };
        var tailList = new List<int> { 7 };
        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            foreach (var first in new[] { Array.Empty<int>(), tail })
            {
                T.Write(() => first.Concat(tail).Concat(Own.Made()).Count());
                T.Write(() => first.Concat(tailList).Concat(Own.Made()).Concat(tail).Sum());
                T.Write(() => T.Show(first.Concat(Own.Made()).Concat(tail).Concat(tailList).ToList()));
                T.Write(() => T.Show(first.Concat(tail).Concat(tailList).Concat(tail).Concat(Own.Made()).ToList()));
            }

            T.Write(() => Own.Made().Concat(tail).Concat(tailList).Count());
            T.Write(() => tailList.Concat(Own.Made()).Concat(Own.Made()).Sum());
        }

        Own.Fail = false;
        T.Write(() => tail.Concat(tail).Concat(tailList).Count());
        """;

    // Two gigabytes in one array used twice, then in one list used twice.
    private const string Overflow = """
        var most = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        if (most < 4L << 30)
        {
            Console.WriteLine("skipped: under 4 GB of memory");
            return;
        }

        var big = new byte[1 << 30];
        T.Write(() => big.Concat(big).Count());
        T.Write(() => big.Concat(big).ToList().Count);
        T.Write(() => big.Concat(new byte[1]).Concat(big).Count());
        T.Write(() => big.Concat(new byte[1]).Concat(big).ToList().Count);
        T.Write(() => big.Append((byte)1).Concat(big).Any());
        T.Write(() => big.Prepend((byte)1).Prepend((byte)2).Concat(big).Any());
        T.Write(() => big.Concat(big).Append((byte)1).Any());
        T.Write(() => big.Append((byte)1).Concat(new byte[1]).Any());
        big = null!;
        var list = new List<byte>();
        System.Runtime.InteropServices.CollectionsMarshal.SetCount(list, 1 << 30);
        T.Write(() => list.Concat(list).Count());
        T.Write(() => list.Concat(new List<byte> { 1 }).Concat(list).ToList().Count);
        T.Write(() => list.Append((byte)1).Concat(list).Any());
        """;

    [Theory]
    [InlineData(Values)]
    [InlineData(Moments)]
    [InlineData(Subclass)]
    [InlineData(Overflow)]
    public void SeveralConcatLinksGiveWhatSystemLinqGives(string program)
    {
        var source = Head + program + Tools;

        Parity.Intercepted(source);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(chain => chain.Chain.StartsWith("Concat.", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    [Theory]
    [InlineData("CC", 0)]
    [InlineData("CL", 1)]
    public void ALaterLinkGivesTheCarrierBackBeforeItRaisesAndTestsOnlyAListOperand(string links, int tests)
    {
        var methods = Methods(EmitterPlans.Build(links, TerminalKind.Count));

        var shared = methods.Single(method => method.Identifier.Text == "Concat1").Body!.Statements;
        var raise = shared.Select(statement => statement.ToString())
            .First(text => text.Contains("\"second\"", StringComparison.Ordinal));
        var thin = methods.Single(method => method.Identifier.Text == "Concat1_0");

        Assert.Contains("_source = null", raise, StringComparison.Ordinal);
        Assert.Contains("_concat0 = null", raise, StringComparison.Ordinal);
        Assert.True(raise.IndexOf("_source = null", StringComparison.Ordinal)
            < raise.IndexOf("\"second\"", StringComparison.Ordinal));
        Assert.Equal(tests, shared.ToString().Split("GetType()").Length - 1);
        Assert.Equal(
            ["IEnumerable<int> first", "IEnumerable<int> second"],
            thin.ParameterList.Parameters.Select(one => one.Type + " " + one.Identifier.Text));
        Assert.Contains("first is Carrier", thin.Body!.ToString(), StringComparison.Ordinal);
    }

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render()).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
