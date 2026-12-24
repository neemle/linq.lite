using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DistinctOperatorTests
{
    private const string Locals = """
        Key[] keys = { new(1), new(2), new(1), new(3), new(2) };

        """;

    private const string Types = """

        sealed class Key(int value)
        {
            public int Value => value;
            public override int GetHashCode() { Console.Write("h" + value + " "); return value % 2; }
            public override bool Equals(object? other)
            {
                Console.Write("e" + value + ((Key)other!).Value + " ");
                return other is Key key && key.Value == value;
            }
            public override string ToString() => "k" + value;
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Single()",
        ".ToList()", ".ToArray()", ".Where(_ => true).Count()", ".Where(_ => true).First()", ".Count(_ => true)",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).ToList()",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).First()",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).Count()",
        ".Take(2).ToList()", ".Skip(1).ToArray()",
    ];

    [Theory]
    [InlineData("a")]
    [InlineData("l")]
    [InlineData("none")]
    [InlineData("a.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("keys")]
    public void EveryTerminalAnswersAndComparesAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + ".Distinct()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }

    [Fact]
    public void ContainsAndTheFailuresAreSystemLinqs()
    {
        string[] chains =
        [
            "a.Distinct().Contains(2)",
            "a.Distinct().Distinct().First()",
            "keys.Distinct().Distinct().Any()",
            "keys.Distinct().Distinct().Contains(keys[3])",
            "keys.Distinct().Contains(keys[3])",
            "l.Where(p).Distinct().Contains(9)",
            "((int[])null!).Distinct().Count()",
            "((List<int>)null!).Distinct().ToList()",
            "a.Where(boom).Distinct().Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }
}
