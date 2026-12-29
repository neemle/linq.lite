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
            runs-on: ubuntu-26.04
          oracle-aot:
            needs: [oracle, oracle-aot-leg, channels]
            if: ${{ !cancelled() }}
          demo-aot:
            strategy:
              matrix:
                arch: [x64, arm64]
          demo-compact:
            strategy:
              matrix:
                arch: [x64, arm64]
          measure-leg:
            needs: [test, demo-aot, demo-jit, channels]
            if: ${{ !cancelled() && needs.test.result == 'success' }}
            strategy:
              matrix:
                arch: [x64, arm64]
            steps:
              - run: dotnet run --project tools/T -c Release -- measure-alloc 10 demo
          measure:
            needs: [measure-leg, channels]
            if: ${{ !cancelled() }}
            steps:
              - run: dotnet run --project tools/T -c Release -- needs-gate
                env:
                  NEEDS: ${{ toJSON(needs) }}
          instr-leg:
            needs: [test, demo-aot, demo-jit, channels]
            if: ${{ !cancelled() && needs.test.result == 'success' }}
            strategy:
              matrix:
                arch: [x64, arm64]
          stack:
            strategy:
              matrix:
                arch: [x64, arm64]
          units-table:
            continue-on-error: true
        """;

    private const string Deletes = "may delete Actions runs";

    private const string Gate = "does not fail unless every job it needs succeeded";

    private const string Measured = "-- measure-alloc 10 demo";

    private const string Step = "run: dotnet run --project tools/T -c Release " + Measured;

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
    [InlineData("retention-days: 7", "fetch-depth: 0", "upload-artifact without retention-days: 7 at line 5")]
    [InlineData("retention-days: 7", "retention-days: 9", "every artifact is kept 7 days")]
    [InlineData("continue-on-error: true", "timeout-minutes: 1", "job units-table is missing")]
    [InlineData("needs: [oracle-leg, channels]", "needs: [channels]", "job oracle is missing")]
    [InlineData("needs: [oracle, oracle-aot-leg, channels]", "needs: [oracle-aot-leg, channels]", "job oracle-aot is")]
    [InlineData("!cancelled() }}", "always() }}", "job oracle is missing")]
    [InlineData("needs: [measure-leg, channels]", "needs: [channels]", "job measure is missing")]
    [InlineData("-- needs-gate", "-- goal-verdict 10", Gate)]
    [InlineData("-- needs-gate", "-- needs-gate\n        continue-on-error: true", Gate)]
    [InlineData("NEEDS: ${{ toJSON(needs) }}", "OTHER: 1", Gate)]
    [InlineData("arch: [x64, arm64]", "arch: [x64]", "job demo-aot is missing")]
    [InlineData("demo-aot, demo-jit, channels]", "demo-jit, channels]", "job measure-leg is missing")]
    [InlineData("needs.test.result == 'success'", "true", "job measure-leg is missing")]
    [InlineData(Measured, "-- demo-aot 10", "job measure-leg builds the Demo")]
    [InlineData(Measured, "-- demo-jit", "job measure-leg builds the Demo")]
    [InlineData(Measured, "-- measure-compact 10 x", "job measure-leg builds the Demo")]
    [InlineData(Measured, "-- consumer samples/X", "job measure-leg builds the Demo")]
    [InlineData(Measured, "-- emit-for-scan x", "job measure-leg builds the Demo")]
    [InlineData(Measured, "-- docker-build -- x", "job measure-leg builds the Demo")]
    [InlineData(Measured, "&& dotnet build x", "job measure-leg builds the Demo")]
    [InlineData(Measured, "&& tools/demo-aot.sh 10", "of .github/workflows/ci.yml calls a shell script")]
    [InlineData(Measured, "&& docker build .", "job measure-leg builds the Demo")]
    public void ABrokenRuleExitsOneAndIsNamed(string from, string to, string problem)
    {
        var at = Good.IndexOf(from, StringComparison.Ordinal);
        Assert.True(at >= 0, from);

        var (code, error) = Check(Good[..at] + to + Good[(at + from.Length)..]);

        Assert.Equal(1, code);
        Assert.Contains(problem, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("demo-aot")]
    [InlineData("demo-compact")]
    [InlineData("measure-leg")]
    [InlineData("instr-leg")]
    [InlineData("stack")]
    public void AMeasuredJobThatLeavesOutAnArchitectureIsNamed(string job)
    {
        var (code, error) = Check(Good.Replace("arch: [x64, arm64]", "arch: [arm64]"));

        Assert.Equal(1, code);
        Assert.Contains(
            $"job {job} is missing from .github/workflows/ci.yml or does not run on both x64 and arm64",
            error,
            StringComparison.Ordinal);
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

    [Theory]
    [InlineData("run: |\n          dotnet test")]
    [InlineData("run: sudo swapon /swap-tests")]
    [InlineData("run: dotnet test; rm x")]
    [InlineData("run: dotnet test && rm x")]
    [InlineData("run: dotnet test > out")]
    [InlineData("run: dotnet test `id`")]
    [InlineData("run: dotnet test $(id)")]
    [InlineData("run: >-\n          dotnet test\n\n          rm x")]
    [InlineData("run: >-\n          dotnet test\n            rm x")]
    [InlineData("run: dotnet test\n          | tee x")]
    [InlineData("run:")]
    [InlineData("shell: bash")]
    public void AStepThatIsNotOneDotnetCommandExitsOne(string step)
    {
        var (code, error) = Check(Good.Replace(Step, step));

        Assert.Equal(1, code);
        Assert.Contains("of .github/workflows/ci.yml: a step is one dotnet command", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("run: dotnet test \"$RUNNER_TEMP/x\" ${{ matrix.a || 'b' }}")]
    [InlineData("run: >-\n          dotnet run --project tools/T --\n          measure-alloc 10 demo")]
    [InlineData("run: dotnet test\n          --no-build")]
    public void OneDotnetCommandMayUseVariablesAndSpanLines(string step)
    {
        Assert.Equal((0, ""), Check(Good.Replace(Step, step)));
    }

    [Theory]
    [InlineData(".githooks/pre-commit", "#!/usr/bin/env bash\n", ".githooks/pre-commit: a git hook is one dotnet call")]
    [InlineData(".githooks/pre-push", "exit 0\n", ".githooks/pre-push: a git hook is one dotnet call")]
    [InlineData("tools/run", "#!/bin/sh\n", "tools/run: a shell script")]
    [InlineData("build", "#!/usr/bin/env zsh\n", "build: a shell script")]
    [InlineData("docker/a.Dockerfile", "FROM x\nRUN set -eu; ls\n", "line 2 of docker/a.Dockerfile: a RUN line is")]
    [InlineData("a.Dockerfile", "RUN dotnet build\n", "line 1 of a.Dockerfile: a RUN line is")]
    [InlineData("a.Dockerfile", "RUN [\"sh\", \"-c\", \"ls\"]\n", "line 1 of a.Dockerfile")]
    [InlineData("a.Dockerfile", "RUN [\"apk\", \"del\", \"x\"]\n", "line 1 of a.Dockerfile")]
    [InlineData("a.Dockerfile", "RUN ['dotnet']\n", "line 1 of a.Dockerfile")]
    [InlineData("a.Dockerfile", "SHELL [\"/bin/bash\", \"-c\"]\n", "line 1 of a.Dockerfile")]
    public void ShellInAHookAScriptOrAnImageExitsOneAndIsNamed(string path, string content, string problem)
    {
        var (code, error) = Check(Good, path, content);

        Assert.Equal(1, code);
        Assert.Contains(problem, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".githooks/pre-commit", "#!/usr/bin/env -S dotnet run --project tools/T -- pre-commit\n")]
    [InlineData("a.Dockerfile", "RUN [\"dotnet\", \"x\"]\nRUN [\"apk\", \"add\", \"zlib\"]\n")]
    public void ADotnetHookAndExecFormImageStepsPass(string path, string content)
    {
        Assert.Equal((0, ""), Check(Good, path, content));
    }

    private const string Fork = "github.event.pull_request.head.repo.full_name == github.repository";

    private const string Own = "fromJSON('[\"self-hosted\", \"a\"]')";

    private const string Unguarded = "lacks the fork guard";

    [Theory]
    [InlineData("runs-on: ubuntu-24.04-arm")]
    [InlineData("runs-on: ${{ matrix.arch == 'arm64' && 'ubuntu-26.04-arm' || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: ${{ (github.event_name == 'push' || " + Fork + ") && " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: >-\n      ${{ (github.event_name == 'push' || " + Fork + ")\n      && matrix.a == 'b' && "
        + Own + " || 'ubuntu-26.04' }}")]
    public void AJobThatKeepsAForkOffTheOwnRunnersPasses(string runner)
    {
        Assert.Equal((0, ""), Check(Good.Replace("runs-on: ubuntu-26.04", runner)));
    }

    [Theory]
    [InlineData("runs-on: self-hosted")]
    [InlineData("runs-on: linqlite")]
    [InlineData("runs-on: [self-hosted, linux]")]
    [InlineData("runs-on:\n      - self-hosted")]
    [InlineData("runs-on:\n      group: Default")]
    [InlineData("runs-on: ${{ matrix.runner }}")]
    [InlineData("runs-on: ${{ " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: ${{ github.event_name == 'push' && " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: ${{ (github.event_name == 'push' || " + Fork + ") || " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: ${{ (github.event_name == 'push' || " + Fork + ") && a || " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("runs-on: ${{ (github.event_name == 'push' || true) && " + Own + " || 'ubuntu-26.04' }}")]
    [InlineData("uses: other/repository/.github/workflows/a.yml@abc")]
    public void AJobThatMayUseAnOwnRunnerWithoutTheForkGuardExitsOne(string runner)
    {
        var (code, error) = Check(Good.Replace("runs-on: ubuntu-26.04", runner));

        Assert.Equal(1, code);
        Assert.Contains(Unguarded, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("jobs:\n  a:\n    runs-on: self-hosted\n")]
    [InlineData("jobs:\n  a: { runs-on: self-hosted }\n")]
    public void EveryWorkflowFileKeepsTheForkGuard(string workflow)
    {
        var (code, error) = Check(Good, ".github/workflows/other.yml", workflow);

        Assert.Equal(1, code);
        Assert.Contains("of .github/workflows/other.yml: a job that may use", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("run: dotnet test ${{ matrix.sdk }}")]
    [InlineData("run: dotnet test \"${{ matrix.leg.branch }}\"")]
    [InlineData("run: dotnet test ${{ needs.a.outputs.b }}")]
    [InlineData("run: dotnet test ${{ format('{0}', steps.a.outputs.b) }}")]
    [InlineData("run: >-\n          dotnet test\n          ${{ github.head_ref }}")]
    public void ACommandThatExpandsAValueMadeElsewhereExitsOne(string step)
    {
        var (code, error) = Check(Good.Replace(Step, step));

        Assert.Equal(1, code);
        Assert.Contains("through env, never as an expression", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("permissions:\n      actions: write")]
    [InlineData("permissions:\n      actions: 'write'")]
    [InlineData("permissions: { contents: read, actions: write }")]
    [InlineData("permissions: write-all")]
    public void AJobThatMayDeleteARunExitsOneAndIsNamed(string rights)
    {
        var (code, error) = Check(Good.Replace("runs-on: ubuntu-26.04", rights));

        Assert.Equal(1, code);
        Assert.Contains(Deletes, error, StringComparison.Ordinal);
    }

    [Fact]
    public void NoWorkflowFileMayDeleteARun()
    {
        var workflow = "permissions:\n  actions: write\njobs:\n  a:\n    runs-on: ubuntu-26.04\n";

        var (code, error) = Check(Good, ".github/workflows/other.yml", workflow);

        Assert.Equal(1, code);
        Assert.Contains("of .github/workflows/other.yml " + Deletes, error, StringComparison.Ordinal);
    }

    [Fact]
    public void ARootWithoutTheWorkflowFails()
    {
        var root = Directory.CreateTempSubdirectory("workflow").FullName;

        Assert.Throws<ToolFailure>(() => Run(root));
    }

    private static (int Code, string Error) Check(string workflow, string? script = null, string content = "true\n")
    {
        var root = Directory.CreateTempSubdirectory("workflow").FullName;
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "init", "-q"]).ExitCode);
        DemoReportFixture.Write(root, ".github/workflows/ci.yml", workflow);
        if (script is not null)
        {
            DemoReportFixture.Write(root, script, content);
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
