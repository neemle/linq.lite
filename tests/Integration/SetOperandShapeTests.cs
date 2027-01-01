using Xunit;

namespace LinqLite.Integration.Tests;

// Quiet keys keep their flags or their set between calls, and the second sequence is read by its own shape.
public sealed class SetOperandShapeTests
{
    private const string Program = """
        #nullable disable
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        int[] ints = { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        int[] more = { 2, 4, 9, 4, 11 };
        List<int> listed = new(more);
        HashSet<int> hashed = new(more);
        byte[] bytes = { 0, 1, 2, 3, 255, 2, 1 };
        byte[] moreBytes = { 2, 255, 9, 9 };
        List<byte> listedBytes = new(moreBytes);
        HashSet<byte> hashedBytes = new(moreBytes);
        sbyte[] signed = { -1, 0, 1, -128, 127, -1 };
        sbyte[] moreSigned = { -1, 127, 5 };
        bool[] flags = { true, true, false };
        bool[] moreFlags = { false };
        Hue[] hues = { Hue.Red, Hue.Blue, Hue.Red, (Hue)7 };
        Hue[] moreHues = { Hue.Blue, (Hue)9 };
        string[] words = { "a", null, "b", "a", "c" };
        string[] moreWords = { "c", null, "d" };
        int[] gone = null;
        IEnumerable<int> odd = new Odd { 2, 3 };
        IEnumerable<byte> oddBytes = new OddBytes { 2, 3 };
        ICollection<int> counted = new Counted<int>(2, 3, 2);
        ICollection<byte> countedBytes = new Counted<byte>(2, 3, 2);

        IEnumerable<int> Read()
        {
            Console.Write("open ");
            yield return 3;
            yield return 9;
            Console.Write("close ");
        }

        static void Show(string name, Func<object> answer)
        {
            for (var round = 0; round < 3; round++)
            {
                try { Console.WriteLine(name + ":" + Text(answer())); }
                catch (Exception e)
                {
                    Console.WriteLine(name + "!" + e.GetType().Name + (e as ArgumentException)?.ParamName);
                }
            }
        }

        static string Text(object value)
        {
            if (value is not IEnumerable all || value is string) return value?.ToString() ?? "null";
            var text = "[";
            foreach (var item in all) text += item + ",";
            return text + "]";
        }

        _ = (Func<object[]>)(() => new object[] { gone, Read() });
        CHAINS

        enum Hue : byte { Red, Green, Blue = 200 }

        sealed class Odd : List<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                Console.Write("odd ");
                yield return 4;
                yield return 6;
            }
        }

        sealed class OddBytes : List<byte>, IEnumerable<byte>
        {
            IEnumerator<byte> IEnumerable<byte>.GetEnumerator()
            {
                Console.Write("oddBytes ");
                yield return 0;
                yield return 255;
            }
        }

        sealed class Counted<T>(params T[] items) : ICollection<T>
        {
            public int Count { get { Console.Write("count "); return items.Length; } }

            public bool IsReadOnly => true;

            public IEnumerator<T> GetEnumerator()
            {
                Console.Write("walk ");
                return ((IEnumerable<T>)items).GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public void Add(T item) => throw new NotSupportedException();

            public void Clear() => throw new NotSupportedException();

            public bool Contains(T item) { Console.Write("contains "); return Array.IndexOf(items, item) >= 0; }

            public void CopyTo(T[] array, int at) { Console.Write("copy "); items.CopyTo(array, at); }

            public bool Remove(T item) => throw new NotSupportedException();
        }
        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Count(x => { Console.Write(\"c\" + x); return true; })", ".ToArray()", ".ToList()",
        ".Max()",
    ];

    [Theory]
    [InlineData("Except")]
    [InlineData("Intersect")]
    [InlineData("Union")]
    public void EveryShapeOfTheSecondSequenceAnswersAsSystemLinqDoes(string link)
    {
        var chains = Pairs(link,
        [
            ("ints", "more"), ("ints", "listed"), ("ints", "hashed"), ("ints", "odd"), ("ints", "counted"),
            ("ints", "Read()"), ("ints", "gone"), ("ints", "Enumerable.Range(2, 3)"),
            ("ints", "Enumerable.Repeat(3, 2)"), ("bytes", "moreBytes"), ("bytes", "listedBytes"),
            ("bytes", "hashedBytes"), ("bytes", "oddBytes"), ("bytes", "countedBytes"), ("signed", "moreSigned"),
            ("flags", "moreFlags"), ("hues", "moreHues"), ("words", "moreWords"),
        ]);

        AssertIntercepted(chains, link);
    }

    [Fact]
    public void TheFiguresOverQuietKeysAnswerAsSystemLinqDoes() => AssertIntercepted(
    [
        "ints.Except(more).Sum()", "ints.Intersect(listed).Sum()", "ints.Union(more).Sum()",
        "ints.Union(listed).Sum()", "ints.Union(odd).Sum()", "bytes.Except(moreBytes).Sum(x => x)",
        "bytes.Union(listedBytes).Sum(x => x)", "ints.Union(more).LongCount()", "ints.DistinctBy(x => x % 3).Sum()",
        "ints.DistinctBy(x => (byte)x).Count()", "ints.DistinctBy(x => (byte)x).ToArray()",
        "ints.UnionBy(more, x => x % 5).Sum()", "ints.UnionBy(listed, x => (byte)x).Count()",
        "ints.ExceptBy(more, x => x).Count()", "ints.ExceptBy(moreBytes, x => (byte)x).Sum()",
        "ints.IntersectBy(listed, x => x).Sum()", "ints.IntersectBy(moreBytes, x => (byte)x).ToList()",
        "words.ExceptBy(moreWords, w => w).Count()", "ints.Except(more).Except(listed).Count()",
        "ints.Except(more).Distinct().Count()", "ints.Except(more).Where(x => x > 2).Count()",
        "ints.Where(x => x > 1).Union(more).Sum()", "bytes.Intersect(moreBytes).Except(listedBytes).Count()",
    ],
    string.Empty);

    // A kept set is the caller's alone: a reentrant call makes another, and one left by a throw is not read again.
    [Fact]
    public void AReentrantCallAThrowAndAWriteDuringTheWalkAreSystemLinqs() => AssertIntercepted(
    [
        "ints.Except(more).Count(x => { if (x == 3) Show(\"in\", () => ints.Except(listed).Count()); return true; })",
        "ints.Union(more).Count(x => x == 5 ? throw new InvalidOperationException() : true)",
        "ints.Union(more).Count()",
        "ints.Except(more).Sum(x => x == 5 ? throw new InvalidOperationException() : x)",
        "ints.Except(more).Sum()",
        "ints.Union(listed).Count(x => { if (x == 11) listed.Add(12); return true; })",
        "ints.Union(more).Count(x => { if (x == 2) more[4] = 13; return true; })",
        "ints.Except(listed).Count(x => { listed.Add(x); return true; })",
        "new[] { 7 }.Union(listed).Sum(x => { if (x == 2) listed.Add(1); return x; })",
    ],
    string.Empty);

    private static IEnumerable<string> Pairs(string link, (string First, string Second)[] pairs) =>
        pairs.SelectMany(pair => Terminals.Select(terminal => pair.First + "." + link + "(" + pair.Second + ")"
            + terminal));

    private static void AssertIntercepted(IEnumerable<string> chains, string link)
    {
        var shows = chains.Select((chain, number) => "Show(\"" + number + "\", () => " + chain + ");");
        var source = Program.Replace("CHAINS", string.Join("\n", shows), StringComparison.Ordinal);
        var run = Harness.Report(source);
        var read = ReportReader.Chains(run.Report)
            .Where(chain => chain.Chain.Contains(link, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(read);
        Assert.All(read, chain => Assert.True(chain.Outcome == "Intercepted", chain.ToString()));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }
}
