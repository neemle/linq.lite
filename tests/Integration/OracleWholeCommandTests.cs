using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleWholeCommandTests
{
    [Fact]
    public void TheWholeProgramAndItsIdsAreGeneratedIntoTheFolder()
    {
        var folder = Path.Join(Directory.CreateTempSubdirectory("oracle-whole").FullName, "out");
        ProcessCall? asked = null;
        using var error = new StringWriter();
        var command = new OracleWholeCommand(
            call =>
            {
                asked = call;
                return new ProcessResult(0, "", "note\n");
            },
            error);

        var code = command.Execute([folder], "root");

        Assert.Equal((0, "note\n"), (code, error.ToString()));
        Assert.True(Directory.Exists(folder));
        Assert.Equal(Path.Join(folder, "gen.txt"), asked!.OutputFile);
        string[] expected =
        [
            "run", "--project", Path.Join("root", "tests", "Oracle", "Gen"), "-c", "Release", "--",
            Path.Join(folder, "OracleProgram.cs"), "--ids", Path.Join(folder, "ids.txt"),
        ];
        Assert.Equal(expected, asked.Arguments);
    }

    [Fact]
    public void AFailedGeneratorPrintsItsListingAndFails()
    {
        var folder = Directory.CreateTempSubdirectory("oracle-whole").FullName;
        using var error = new StringWriter();
        var command = new OracleWholeCommand(
            call =>
            {
                File.WriteAllText(call.OutputFile!, "coverage: missing\n");
                return new ProcessResult(2, "", "");
            },
            error);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute([folder], "root"));

        Assert.Equal("the oracle generator failed with exit code 2", failure.Message);
        Assert.Equal("coverage: missing\n", error.ToString());
        Assert.Throws<ToolUsage>(() => command.Execute([], "root"));
    }
}
