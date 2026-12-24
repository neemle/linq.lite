using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CheckWorkflowCommandTests
{
    private const string Good = """
        name: CI
        jobs:
          oracle-leg:
            steps:
              - uses: actions/upload-artifact@abc
                with:
                  retention-days: 7
          oracle:
            needs: [oracle-leg, channels]
            if: ${{ !cancelled() }}
          oracle-aot-leg:
            runs-on: x
          oracle-aot:
            needs: [oracle, oracle-aot-leg, channels]
            if: ${{ !cancelled() }}
          measure:
            needs: [test, demo-aot, demo-jit, channels]
            if: ${{ !cancelled() && needs.test.result == 'success' }}
            steps:
              - run: dotnet run --project tools/T -c Release -- measure-alloc 10 demo
          instr-leg:
            needs: [test, demo-aot, demo-jit, channels]
            if: ${{ !cancelled() && needs.test.result == 'success' }}
          units-table:
            continue-on-error: true
          history:
            needs: [instr-leg, measure, oracle, oracle-aot, oracle-aot-leg, oracle-leg, units-table]
        """;

    private const string Measured = "-- measure-alloc 10 demo";

    [Fact]
    public void TheWorkflowOfTheRepositoryPasses()
    {
        var (code, error) = Run(RepoRoot.Find());

        Assert.Equal((0, ""), (code, error));
    }

    [Fact]
    public void AWorkflowThatKeepsEveryRulePasses()
    {
        Assert.Equal((0, ""), Check(Good));
    }

    [Theory]
    [InlineData("needs: [instr-leg, measure,", "needs: [measure,", "needs of the history job differ")]
    [InlineData("needs: [instr-leg,", "needs: [ghost, instr-leg,", "not a job [ghost]")]
    [InlineData("retention-days: 7", "fetch-depth: 0", "upload-artifact without retention-days: 7 at line 5")]
    [InlineData("retention-days: 7", "retention-days: 9", "line 7 of")]
    [InlineData("runs-on: x", "env:\n      WINDOW_DAYS: \"1\"", "the window of prune-runs is 7 days")]
    [InlineData("continue-on-error: true", "timeout-minutes: 1", "job units-table is missing")]
    [InlineData("needs: [oracle-leg, channels]", "needs: [channels]", "job oracle is missing")]
    [InlineData("needs: [oracle, oracle-aot-leg, channels]", "needs: [oracle-aot-leg, channels]", "job oracle-aot is")]
    [InlineData("!cancelled() }}", "always() }}", "job oracle is missing")]
    [InlineData("demo-aot, demo-jit, channels]", "demo-jit, channels]", "job measure is missing")]
    [InlineData("needs.test.result == 'success'", "true", "job measure is missing")]
    [InlineData(Measured, "-- demo-aot 10", "job measure builds the Demo")]
    [InlineData(Measured, "-- demo-jit", "job measure builds the Demo")]
    [InlineData(Measured, "-- consumer samples/X", "job measure builds the Demo")]
    [InlineData(Measured, "&& dotnet build x", "job measure builds the Demo")]
    [InlineData(Measured, "&& tools/demo-aot.sh 10", "of .github/workflows/ci.yml calls a shell script")]
    [InlineData(Measured, "&& docker build .", "job measure builds the Demo")]
    public void ABrokenRuleExitsOneAndIsNamed(string from, string to, string problem)
    {
        var at = Good.IndexOf(from, StringComparison.Ordinal);
        Assert.True(at >= 0, from);

        var (code, error) = Check(Good[..at] + to + Good[(at + from.Length)..]);

        Assert.Equal(1, code);
        Assert.Contains(problem, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("scripts/a.sh")]
    [InlineData("a.sh")]
    public void AShellScriptInTheRepositoryExitsOneAndIsNamed(string script)
    {
        var (code, error) = Check(Good, script);

        Assert.Equal(1, code);
        Assert.Contains(script + ": a shell script", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ARootWithoutTheWorkflowFails()
    {
        var root = Directory.CreateTempSubdirectory("workflow").FullName;

        Assert.Throws<ToolFailure>(() => Run(root));
    }

    private static (int Code, string Error) Check(string workflow, string? script = null)
    {
        var root = Directory.CreateTempSubdirectory("workflow").FullName;
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "init", "-q"]).ExitCode);
        DemoReportFixture.Write(root, ".github/workflows/ci.yml", workflow);
        if (script is not null)
        {
            DemoReportFixture.Write(root, script, "true\n");
        }

        return Run(root);
    }

    private static (int Code, string Error) Run(string root)
    {
        using var error = new StringWriter();
        var code = new CheckWorkflowCommand(error).Run([root]);
        return (code, error.ToString());
    }
}
