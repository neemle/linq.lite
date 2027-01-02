using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ZipOperatorTests
{
    private const string Locals = """
        int[] two = { 10, 20 };
        List<int> many = new() { 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        IEnumerable<int> Lazy()
        {
            try
            {
                Console.Write("start ");
                for (var i = 0; i < 4; i++)
                {
                    Console.Write("z" + i + " ");
                    yield return i;
                }
            }
            finally
            {
                Console.Write("disposed ");
            }
        }

        _ = (Func<object[]>)(() => new object[] { two, many, Lazy() });

        """;

    private const string Enumerables = """

        sealed class Logged(string name, int count) : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                Console.Write("open-" + name + " ");
                return new Cursor(name, count);
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Cursor(string name, int count) : IEnumerator<int>
        {
            private int at = -1;

            public int Current
            {
                get
                {
                    Console.Write("read-" + name + " ");
                    return at;
                }
            }

            object System.Collections.IEnumerator.Current => Current;

            public bool MoveNext()
            {
                Console.Write("move-" + name + " ");
                return ++at < count;
            }

            public void Reset() => at = -1;

            public void Dispose() => Console.Write("close-" + name + " ");
        }

        sealed class Broken : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() => throw new InvalidOperationException("broken");

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Writes(int[] written) : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                for (var i = 0; i < written.Length; i++)
                {
                    written[i] += 10;
                    yield return i;
                }
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Adds(List<int> grown) : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                grown.Add(1);
                return new Cursor("added", 2);
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".ElementAt(2)",
        ".ElementAtOrDefault(9)", ".ToList()", ".ToArray()",
        ".Where(t => { Console.Write(\"w\" + t.First); return t.Second > 1; }).Count()",
        ".Select(t => t.First * 100 + t.Second).Sum()",
    ];

    [Theory]
    [InlineData("a", "two")]
    [InlineData("a", "many")]
    [InlineData("a", "Lazy()")]
    [InlineData("l", "none")]
    [InlineData("l", "Lazy()")]
    [InlineData("none", "Lazy()")]
    [InlineData("a.Where(p)", "two")]
    [InlineData("l.Select(f)", "Lazy()")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string source, string second)
    {
        var chains = Terminals.Select(terminal => source + ".Zip(" + second + ")" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Zip");
    }

    [Theory]
    [InlineData("a.Take(0).Zip(Lazy())")]
    [InlineData("a.Take(2).Zip(Lazy())")]
    [InlineData("a.Select(f).Skip(9).Zip(Lazy())")]
    [InlineData("a.Skip(1).Zip(Lazy())")]
    [InlineData("a.SkipLast(1).Zip(Lazy())")]
    [InlineData("a.SelectMany(x => two).Zip(Lazy())")]
    [InlineData("a.Zip(two).Append((1, 2))")]
    [InlineData("a.Zip(two).Take(0).Except(a.Zip(Lazy()))")]
    public void ACountBeforeTheLinkStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain + ".Count()", chain + ".ToArray()"], Locals);
        var classic = Harness.Classic(source);

        Assert.Empty(classic.Diagnostics);
        Parity.AssertSame(classic, Harness.Run(source));
    }

    // Zip opens its second sequence behind a source that a count emptied, so a second that throws there raises.
    [Theory]
    [InlineData("a.Take(0).Zip(new Broken())")]
    [InlineData("a.Select(f).Skip(9).Zip(new Broken())")]
    [InlineData("a.Zip(two).Take(0).Except(a.Zip(new Broken()))")]
    public void ASecondSequenceThatThrowsBehindACountRaisesAsSystemLinqRaisesIt(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain + ".Count()", chain + ".ToArray()"], Locals) + Enumerables;
        var classic = Harness.Classic(source);

        Assert.Contains("0!InvalidOperationException", classic.Output, StringComparison.Ordinal);
        Assert.Contains("1!InvalidOperationException", classic.Output, StringComparison.Ordinal);
        Parity.AssertSame(classic, Harness.Run(source));
    }

    [Fact]
    public void ASecondZipInOneChainStaysSystemLinqs()
    {
        const string source = """
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            int[] b = { 4, 5 };
            Console.WriteLine(a.Zip(b).Zip(a).Count());
            """;

        Parity.Untouched(source);
    }

    [Theory]
    [InlineData("a.Take(0).Zip(a).Count()")]
    [InlineData("a.Skip(1).Zip(a).ToList()")]
    [InlineData("a.SelectMany(x => new[] { x }).Zip(a).Count()")]
    [InlineData("a.Zip(a).Append((1, 2)).Count()")]
    public void ALinkThatWouldChangeTheOrderOfTheCursorsStaysSystemLinqs(string chain)
    {
        var source = $$"""
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Console.WriteLine({{chain}});
            """;

        Parity.Untouched(source);
    }

    [Fact]
    public void TheEnumeratorsOpenReadAndCloseAsZipIteratorHasThem()
    {
        string[] chains =
        [
            "a.Zip(new Logged(\"b\", 3), new Logged(\"c\", 2)).Count()",
            "a.Zip(new Logged(\"b\", 3), new Broken()).Count()",
            "l.Zip(new Logged(\"b\", 3), new Broken()).Count()",
            "a.Except(new Broken()).Zip(new Logged(\"b\", 3)).Count()",
            "a.Zip(new Logged(\"b\", 3)).Except(new[] { (1, 0) }).Count()",
            "a.Zip(new Writes(a)).Select(t => t.First * 100 + t.Second).ToArray()",
            "a.Zip(new Writes(a)).Take(3).ToList()",
            "many.Zip(new Adds(many)).Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Enumerables, "Zip");
    }

    // A set the carrier keeps is given back after the cursor's try, and each call starts with it empty.
    [Fact]
    public void ASetLinkBeforeTheLinkIsGeneratedAndAnswersAsSystemLinqDoes()
    {
        string[] chains =
        [
            "a.Except(two).Zip(two).Count()",
            "a.Except(new Logged(\"x\", 2)).Zip(new Logged(\"b\", 3)).Count()",
            "a.Except(new Logged(\"x\", 2)).Zip(new Broken()).Count()",
            "l.Intersect(new Logged(\"x\", 3)).Zip(new Logged(\"b\", 3), (x, y) => x * 10 + y).Sum()",
            "a.ExceptBy(new Logged(\"x\", 2), f).Zip(two).LongCount()",
            "l.IntersectBy(two, x => x * 10).Zip(two, two).Sum(t => t.First + t.Second)",
            "a.Except(new Logged(\"x\", 1)).Except(new Logged(\"y\", 2)).Zip(new Logged(\"b\", 3)).Count()",
            "a.Except(two).Zip(two).Select(t => t.First).Count(q)",
            "a.Distinct().Except(two).Zip(two).Count()",
            "a.Where(p).Except(new[] { 3 }).Zip(two).Count()",
            "again(two) * 100 + again(a) * 10 + again(two)",
        ];
        const string again = "Func<IEnumerable<int>, int> again = s => a.Except(s).Zip(a).Count();\n";

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals + again) + Enumerables, "Zip");
    }

    [Fact]
    public void TheLinkFailsWhereSystemLinqFails()
    {
        string[] chains =
        [
            "((int[])null!).Zip(two).Count()",
            "a.Zip((int[])null!).Count()",
            "((List<int>)null!).Zip((int[])null!).Count()",
            "a.Zip(Lazy()).Select(t => boom(t.First)).Count()",
            "a.Zip(many).Select(t => { if (t.First == 2) { many.Add(1); } return t.Second; }).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Zip");
    }
}
