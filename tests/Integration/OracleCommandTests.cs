using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCommandTests
{
    [Fact]
    public void OffAndOnThatAgreeWithTheGeneratorPassAndTheOutputIsKept()
    {
        var fixture = new OracleRunFixture();

        var (code, output, error) = Run(fixture, "1/5");

        Assert.Equal((0, ""), (code, error));
        var lines = output.ReplaceLineEndings("\n").Split('\n');
        Assert.Equal(["coverage: all", "mode: exhaustive"], lines[..2]);
        Assert.Contains("off: 2 records, 2 expected", lines);
        Assert.Contains("on: 3 interceptors, the report lists 2 chains intercepted and 1 refused", lines);
        Assert.Contains("oracle: off and on identical", lines);
        Assert.Contains("oracle: off and on identical with the size-optimised System.Linq", lines);
        Assert.Equal(fixture.On, File.ReadAllText(Path.Join(fixture.Work, "on", "compact.txt")));
        Assert.Equal(["--shard", "1/5"], fixture.Calls[0].Arguments.TakeLast(2));
        Assert.Equal(fixture.Generator, File.ReadAllText(Path.Join(fixture.Work, "gen.txt")));
        Assert.Equal(fixture.Switch, File.ReadAllText(Path.Join(fixture.Work, "off", "switch.txt")));
        Assert.Equal(fixture.Switch, File.ReadAllText(Path.Join(fixture.Work, "on", "switch.txt")));
    }

    [Theory]
    [InlineData("System.Linq.Enumerable.IsSizeOptimized=True\n", 0, "off: the run did not see the speed-optimised ")]
    [InlineData("x System.Linq.Enumerable.IsSizeOptimized=False\n", 0, "off: the run did not see the speed-optimised ")]
    [InlineData("boom\n", 0, "off: the run did not see the speed-optimised ")]
    [InlineData("System.Linq.Enumerable.IsSizeOptimized=False\n", 3, "off: the run failed with exit code 3")]
    public void ARunThatFailsOrSawAnotherLinqShowsItsStandardErrorAndFails(string printed, int exit, string problem)
    {
        var fixture = new OracleRunFixture { Switch = printed, RunExit = exit };
        using var error = new StringWriter();
        var command = new OracleCommand(fixture.Run, Context(fixture, TextWriter.Null), error);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute([], fixture.Root));

        Assert.StartsWith(problem, failure.Message, StringComparison.Ordinal);
        Assert.Equal(printed, error.ToString());
    }

    [Theory]
    [InlineData("Off", "a\t1\n", "off: records differ from the number printed by the generator")]
    [InlineData("On", "a\t1\nb\t3\n", "oracle: off and on differ")]
    [InlineData("Report", "", "on: the build wrote no report at ")]
    [InlineData("Report", "\"ruleId\": \"LQL0001\",", "on: the report lists 1 intercepted chains with 0 links")]
    [InlineData("Generator", "0 0 0 0 0\n", "the generator printed no chains")]
    [InlineData("Generator", "3 3 2\n", "the last line of the generator is no five counts")]
    [InlineData("Generator", "refused Distinct Select.Distinct - 2\n3 3 2 1 2\n", "on: the refused chains")]
    [InlineData("Generator", "refused Distinct Select.Distinct Sum 1\n3 3 2 1 2\n", "on: the refused chains")]
    public void ARunThatDisagreesFails(string changed, string value, string problem)
    {
        var fixture = new OracleRunFixture();
        typeof(OracleRunFixture).GetProperty(changed)!.SetValue(fixture, value);

        var failure = Assert.Throws<ToolFailure>(() => Run(fixture));

        Assert.StartsWith(problem, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstDifferingRecordIsNamed()
    {
        var fixture = new OracleRunFixture { On = "a\t1\nb\t3\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var command = new OracleCommand(fixture.Run, Context(fixture, TextWriter.Null), error);

        Assert.Throws<ToolFailure>(() => command.Execute([], fixture.Root));

        Assert.Equal("first differing record: b\noff: b\t2\non:  b\t3\n", error.ToString());
    }

    [Theory]
    [InlineData("CompactSwitch", "System.Linq.Enumerable.IsSizeOptimized=False\n",
        "off: the run did not see the compact System.Linq")]
    [InlineData("CompactOn", "a\t1\nb\t3\n", "oracle: off and on differ")]
    [InlineData("CompactOn", "a\t1\n", "on: the compact run wrote another number of records than 2")]
    public void ACompactRunThatDisagreesFails(string changed, string value, string problem)
    {
        var fixture = new OracleRunFixture();
        typeof(OracleRunFixture).GetProperty(changed)!.SetValue(fixture, value);

        var failure = Assert.Throws<ToolFailure>(() => Run(fixture));

        Assert.StartsWith(problem, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnotherNumberOfInterceptorsFails()
    {
        var fixture = new OracleRunFixture { Interceptors = 2 };

        var failure = Assert.Throws<ToolFailure>(() => Run(fixture));

        Assert.Equal("on: 2 interceptors for 3 expected by the table", failure.Message);
    }

    [Fact]
    public void AFailedGeneratorShowsItsCoverageAndSamplingLinesAndBuildsNothing()
    {
        var fixture = new OracleRunFixture { GeneratorExit = 1, Generator = "sampling: x\nmode: y\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var command = new OracleCommand(fixture.Run, Context(fixture, TextWriter.Null), error);

        Assert.Throws<ToolFailure>(() => command.Execute([], fixture.Root));

        Assert.Equal("sampling: x\n", error.ToString());
        Assert.Single(fixture.Calls);
    }

    private static ToolContext Context(OracleRunFixture fixture, TextWriter output)
    {
        return new ToolContext(output, name => name == "ORACLE_OUT" ? fixture.Work : null);
    }

    private static (int Code, string Output, string Error) Run(OracleRunFixture fixture, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = new OracleCommand(fixture.Run, Context(fixture, output), error);
        var code = command.Execute(args, fixture.Root);
        return (code, output.ToString(), error.ToString());
    }
}
