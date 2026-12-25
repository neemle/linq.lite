using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GroupByOperatorTests
{
    private const string Locals = """
        string?[] words = { "b", null, "a", "B", null, "c", "a" };
        List<int> many = Enumerable.Range(0, 40).Select(x => x * 7 % 31).ToList();
        IEnumerable<int> mixed = many;
        Func<int, int> key = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, int> own = x => { Console.Write("o" + x + " "); return x; };
        Func<IGrouping<int, int>, string> show = g =>
        {
            Console.Write("s" + g.Key + " ");
            return g.Key + ":" + g.Count() + ":" + string.Join(";", g.ToArray());
        };
        Func<IGrouping<int, int>, bool> big = g => { Console.Write("b" + g.Key + " "); return g.Key != 2; };
        Func<IGrouping<int, int>, IEnumerable<int>> items = g => g;
        IEqualityComparer<int> eq = new Logged();
        _ = (Func<object[]>)(() => new object[] { words, mixed, key, own, show, big, items, eq });

        """;

    private const string Types = """

        sealed class Logged : IEqualityComparer<int>
        {
            public bool Equals(int x, int y)
            {
                Console.Write("e" + x + "," + y + " ");
                return x % 5 == y % 5;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 5 == 0 ? 7 : value % 5;
            }
        }

        readonly record struct Hashed(int Value)
        {
            public override int GetHashCode()
            {
                Console.Write("g" + Value + " ");
                return Value % 2;
            }

            public bool Equals(Hashed other)
            {
                Console.Write("q" + Value + "," + other.Value + " ");
                return Value == other.Value;
            }
        }

        sealed class Named(int value)
        {
            public int Value { get; } = value;

            public override int GetHashCode()
            {
                Console.Write("n" + Value + " ");
                return Value;
            }

            public override bool Equals(object? other) => other is Named named && named.Value == Value;
        }

        static class Probe
        {
            public static string Of(IGrouping<int, int> group)
            {
                var list = (IList<int>)group;
                var copied = new int[list.Count + 1];
                list.CopyTo(copied, 1);
                var first = group.GetEnumerator();
                var second = group.GetEnumerator();
                var before = Failed(() => first.Current);
                var walked = "";
                while (first.MoveNext())
                {
                    walked += first.Current + ",";
                }

                var after = first.Current + " " + first.MoveNext();
                first.Reset();
                var loose = ((System.Collections.IEnumerable)group).GetEnumerator();
                var moved = loose.MoveNext() + " " + loose.Current;
                return string.Join(" ", group.Key, list.Count, list.IsReadOnly, list[0], list.Contains(4),
                    list.Contains(99), list.IndexOf(4), list.IndexOf(99), string.Join(",", copied), before, walked,
                    after, first.MoveNext(), second.MoveNext(), ReferenceEquals(first, second), moved,
                    Failed(() => list[list.Count]), Failed(() => list[-1]), Failed(() => { list[0] = 1; return 0; }),
                    Failed(() => { list.Add(1); return 0; }), Failed(() => { list.Clear(); return 0; }),
                    Failed(() => list.Remove(1) ? 1 : 0), Failed(() => { list.Insert(0, 1); return 0; }),
                    Failed(() => { list.RemoveAt(0); return 0; }), group.Equals(group), group is IList<int>);
            }

            private static string Failed(Func<int> call)
            {
                try
                {
                    return "=" + call();
                }
                catch (Exception e)
                {
                    return e.GetType().Name + (e is ArgumentException a ? ":" + a.ParamName : "");
                }
            }
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".ElementAt(1)",
        ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".Single()", ".SingleOrDefault()", ".ToList()", ".ToArray()",
        ".Contains(null!)", ".Count(big)", ".First(big)", ".Last(big)", ".Any(big)", ".All(big)",
        ".Select(show).ToList()", ".Select(show).ToArray()", ".Select(show).First()", ".Select(show).Last()",
        ".Select(show).ElementAt(1)", ".Select(show).Any()", ".Select(show).Count()", ".Where(big).Count()",
        ".Where(big).Select(show).ToArray()", ".Where(big).ToList()", ".TakeWhile(big).Count()",
        ".SkipWhile(big).ToList()", ".SelectMany(items).Sum()",
        ".ToDictionary(g => g.Key, g => g.Count())",
    ];

    [Theory]
    [InlineData("a", "GroupBy(key)")]
    [InlineData("l", "GroupBy(key)")]
    [InlineData("many", "GroupBy(own)")]
    [InlineData("many.Where(p)", "GroupBy(key)")]
    [InlineData("a.Select(f)", "GroupBy(key)")]
    [InlineData("many.Skip(2).Take(9)", "GroupBy(key)")]
    [InlineData("a.TakeWhile(q)", "GroupBy(key)")]
    [InlineData("none", "GroupBy(key)")]
    [InlineData("ln", "GroupBy(key)")]
    [InlineData("a.Where(x => x > 9)", "GroupBy(key)")]
    public void EveryWalkedTerminalOverGroupByAnswersAsSystemLinqDoes(string source, string link)
    {
        var chains = Terminals.Select(terminal => source + "." + link + terminal);

        Assert(chains);
    }

    [Fact]
    public void KeysOfEveryKindAreHashedAndComparedAsSystemLinqDoes()
    {
        string[] chains =
        [
            "words.GroupBy(x => x).Select(g => g.Key + \"=\" + g.Count()).ToList()",
            "words.GroupBy(x => x).Count()",
            "many.GroupBy(x => new Hashed(x % 17)).Count()",
            "many.GroupBy(x => new Hashed(x % 17)).ToList()",
            "many.GroupBy(x => new Named(x % 9)).ToArray()",
            "many.GroupBy(x => (x % 2, x % 3)).Select(g => g.Key + \":\" + g.Sum()).ToList()",
            "many.GroupBy(x => x % 29).Select(g => g.Key + \":\" + g.Count()).ToArray()",
            "a.GroupBy(x => new Hashed(x)).Any()",
        ];

        Assert(chains);
    }

    [Fact]
    public void AGroupingAnswersEveryProbeAsSystemLinqsOwnDoes()
    {
        string[] chains =
        [
            "Probe.Of(a.GroupBy(key).First())",
            "Probe.Of(many.GroupBy(key).Last())",
            "a.GroupBy(x => x % 2).Select(Probe.Of).ToList()",
        ];

        Assert(chains);
    }

    [Fact]
    public void ALaterLambdaThatWritesTheSourceChangesNoGroup()
    {
        string[] chains =
        [
            "a.GroupBy(key).Select(g => { a[6] = 100; return string.Join(\",\", g); }).ToList()",
            "l.GroupBy(key).Select(g => { l.Add(3); return string.Join(\",\", g); }).ToArray()",
            "l.GroupBy(x => { l.Add(1); return x; }).Count()",
        ];

        Assert(chains);
    }

    [Fact]
    public void GroupByFailsWhereSystemLinqFailsAndWithItsParameter()
    {
        string[] chains =
        [
            "((int[])null!).GroupBy(key).Count()",
            "((List<int>)null!).GroupBy(key).ToList()",
            "a.GroupBy((Func<int, int>)null!).Count()",
            "none.GroupBy((Func<int, int>)null!).ToArray()",
            "a.GroupBy(x => boom(x) ? x : 0).Any()",
            "a.GroupBy(x => boom(x) ? x : 0).First()",
            "none.GroupBy(key).First()",
            "a.Where(x => x > 9).GroupBy(key).Last()",
            "a.GroupBy(x => x).Single()",
        ];

        Assert(chains);
    }

    [Fact]
    public void AWalkLeftEarlyBeforeTheGroupsLeavesNoGroupUnread()
    {
        const string Doubled = "a.SelectMany(x => new[] { 2 * x, 2 * x + 1 }).TakeWhile(x => x < 8)";
        string[] chains =
        [
            Doubled + ".GroupBy(x => x % 2).SelectMany(g => g).Sum()",
            Doubled + ".GroupBy(x => x % 2).SelectMany(g => g).TakeWhile(x => x < 6).Sum()",
            Doubled + ".GroupBy(x => x % 2).TakeWhile(g => g.Key < 9).SelectMany(g => g).Sum()",
        ];

        Assert(chains);
    }

    [Fact]
    public void TheGroupsSelectManyIsAskedForAreAnsweredAsSystemLinqAnswersThem()
    {
        const string Wide = "a.SelectMany(x => new int[x * 9]).GroupBy(x => x % 2)";
        string[] chains =
        [
            "a.GroupBy(x => x % 3).SelectMany(g => g).ToList()",
            "a.GroupBy(x => x % 3).SelectMany(g => g).ToArray()",
            "a.GroupBy(x => x % 3).SelectMany(g => g).Count()",
            "a.GroupBy(x => x % 3).SelectMany(g => g).Contains(2)",
            Wide + ".SelectMany(g => g).ToList()",
        ];

        Assert(chains);
    }

    [Theory]
    [InlineData("a.GroupBy(x => x % 3).Skip(1).Count()")]
    [InlineData("a.GroupBy(x => x % 3).Take(2).ToList()")]
    [InlineData("a.GroupBy(x => x % 3).Append(null!).Count()")]
    [InlineData("a.GroupBy(x => x % 3).Reverse().ToList()")]
    [InlineData("a.GroupBy(x => x % 3).GroupBy(g => g.Key % 2).Count()")]
    [InlineData("a.Append(1).GroupBy(x => x % 3).Count()")]
    [InlineData("(from x in a group x by x % 2).Count()")]
    public void AChainBesideALinkWithItsOwnIteratorStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Locals) + Types;

        var run = Harness.Report(source);

        Xunit.Assert.DoesNotContain(ReportReader.Chains(run.Report), item => item.Outcome == "Intercepted"
            && (item.Chain.Contains("GroupBy", StringComparison.Ordinal)
                || item.Chain.Contains("group x", StringComparison.Ordinal)));
        Parity.AssertSame(Harness.Classic(source), run.Result);
    }

    private static void Assert(IEnumerable<string> chains) =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "GroupBy");
}
