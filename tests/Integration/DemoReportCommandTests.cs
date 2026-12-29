using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoReportCommandTests
{
    private const string Source = """
        class Scenarios
        {
            new("plain", () => values.Where(x => x > 1).Skip(1).Take(2).Append(3).Prepend(4).Concat(more).Count()),
            new("counted", () => values.Count(x => x > 2) + Run(
                values.Where(x => x > 1).Count(x => x > 2))),
            new("summed", () => values.Where((x, i) => x > i).Sum(x => x)),
            new("refused-shuffle", () => values.Shuffle().Count()),
            new("folded", () => values.Aggregate(0, (a, x) => a + x)),
            new("generated", () => Enumerable.Range(0, 3).LongCount() + Enumerable.Repeat(1, 2).LongCount()),
        }
        """;

    private const string Expected = "plain: 1\ncounted: 1\nsummed: 6\nrefused-shuffle: 2\nfolded: 3\ngenerated: 5\n";

    private static readonly (string Rule, string File, int Line)[] Seen =
    [
        ("LQL0001", "Scenarios.cs", 3), ("LQL0001", "Scenarios.cs", 5), ("LQL0001", "Scenarios.cs", 6),
        ("LQL0002", "Scenarios.cs", 7), ("LQL0002", "Scenarios.cs", 7), ("LQL0001", "Scenarios.cs", 8),
        ("LQL0001", "Scenarios.cs", 9), ("LQL0001", "Scenarios.cs", 9),
    ];

    [Fact]
    public void AReportThatAgreesWithTheScenariosPasses()
    {
        var (code, output, error) = Run(Source, Expected, Seen, [], 16);

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(
            "demo report: 8 chains, each reported as expected; 16 interceptors generated; "
            + "every operator and terminal of the unit table has a scenario" + Environment.NewLine,
            output);
    }

    [Fact]
    public void AChainBehindItsArrowOrBehindTheScenariosOtherArgumentsIsRead()
    {
        const string Wrapped = """
            class Scenarios
            {
                new("after-arrow", Gate.Zero, () =>
                    values.Where(x => x > 1).Skip(1).Take(2).Append(3).Prepend(4).Concat(more).Count()),
                new("after-gate", Gate.Zero,
                    () => values.Where((x, i) => x > i).Sum(x => x)),
                new("folded", () => values.Aggregate(0, (a, x) => a + x) + values.Count(x => x > 2)),
                new("generated", () => Enumerable.Range(0, 3).LongCount() + Enumerable.Repeat(1, 2).LongCount()),
            }
            """;
        (string, string, int)[] seen =
        [
            ("LQL0001", "Scenarios.cs", 4), ("LQL0001", "Scenarios.cs", 6), ("LQL0001", "Scenarios.cs", 7),
            ("LQL0001", "Scenarios.cs", 7), ("LQL0001", "Scenarios.cs", 8), ("LQL0001", "Scenarios.cs", 8),
            ("CS0162", "LinqLite.g.cs", 398),
        ];

        // Seven calls behind the arrow, two behind the gate, one in each of the two chains of the third scenario and
        // two in each of the two chains of the last.
        var (code, _, error) = Run(
            Wrapped, "after-arrow: 1\nafter-gate: 2\nfolded: 3\ngenerated: 5\n", seen, [], 15);

        Assert.Equal((0, ""), (code, error));
    }

    [Fact]
    public void ACallWrittenWithItsTypeArgumentsIsOneOfTheChain()
    {
        var source = Source.Replace(
            "\n}", "\n    new(\"cast\", () => grid.Cast<object>().Count()),\n}", StringComparison.Ordinal);

        var (code, _, error) = Run(source, Expected + "cast: 9\n", [.. Seen, ("LQL0001", "Scenarios.cs", 10)], [], 18);

        Assert.Equal((0, ""), (code, error));
    }

    [Fact]
    public void AnInterceptedChainOfTheGeneratorOffBuildFails()
    {
        var (code, output, error) = Run(Source, Expected, Seen, [("LQL0001", "Scenarios.cs", 3)], 16);

        Assert.Equal((1, ""), (code, output));
        Assert.Contains("the generator-off build reports intercepted chains", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AChainThatIsNotReportedFailsAndNamesTheScenario()
    {
        var (code, _, error) = Run(Source, Expected, [.. Seen.Skip(1)], [], 16);

        Assert.Equal(1, code);
        Assert.Contains("plain (Scenarios.cs:3): 0 intercepted, 0 refused, expected 1 and 0", error);
        Assert.Contains("7 chains reported, the scenarios have 8", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(17)]
    public void AnotherNumberOfInterceptorsFails(int made)
    {
        var (code, _, error) = Run(Source, Expected, Seen, [], made);

        Assert.Equal(1, code);
        Assert.Contains($"{made} InterceptsLocation attributes", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".Prepend(4)", ".OfType()", "scenario line Scenarios.cs:3 has an unexpected call OfType")]
    [InlineData("\"refused-shuffle\"", "\"shuffle\"", "scenario shuffle has a Shuffle")]
    [InlineData("new(\"folded\",", "new(\"renamed\",", "scenario folded is not in a source of samples/Demo")]
    [InlineData(".Skip(1)", "", "Skip of the unit table occurs in no scenario")]
    [InlineData(".Concat(more)", "", "Concat of the unit table occurs in no scenario")]
    [InlineData("(x, i) => x > i", "x => x > 1", "WhereIndexed of the unit table occurs in no scenario")]
    [InlineData(".Count(x => x > 2)", ".Count()", "CountPredicate of the unit table occurs in no scenario")]
    [InlineData("new(\"folded\",", "also(\"folded\",", "list different scenarios")]
    public void AScenarioThatBreaksARuleFails(string from, string to, string problem)
    {
        var source = Source.Replace(from, to, StringComparison.Ordinal);
        var expected = from == "\"refused-shuffle\""
            ? Expected.Replace("refused-shuffle", "shuffle", StringComparison.Ordinal)
            : Expected;

        var (code, _, error) = Run(source, expected, Seen, [], 16);

        Assert.Equal(1, code);
        Assert.Contains(problem, error, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingReportFailsAndOneArgumentIsAUsageError()
    {
        using var error = new StringWriter();
        var command = new DemoReportCommand(TextWriter.Null, error);

        Assert.Equal(2, command.Execute(["a"], ""));
        Assert.Contains("usage: demo-report", error.ToString(), StringComparison.Ordinal);
        Assert.Throws<ToolFailure>(() => command.Execute(["absent.sarif", "absent.sarif"], ""));
    }

    private static (int Code, string Output, string Error) Run(
        string source,
        string expected,
        (string Rule, string File, int Line)[] on,
        (string Rule, string File, int Line)[] off,
        int interceptors)
    {
        var root = DemoReportFixture.Root(source, expected);
        DemoReportFixture.Write(root, "on/report.sarif", DemoReportFixture.Sarif(on));
        DemoReportFixture.Write(root, "off/report.sarif", DemoReportFixture.Sarif(off));
        DemoReportFixture.Write(
            root, "on/gen/g/a.cs", string.Concat(Enumerable.Repeat("[InterceptsLocation(1)]", interceptors)));
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new DemoReportCommand(output, error).Execute(
            [Path.Join(root, "on", "report.sarif"), Path.Join(root, "off", "report.sarif")], root);
        return (code, output.ToString(), error.ToString());
    }
}
