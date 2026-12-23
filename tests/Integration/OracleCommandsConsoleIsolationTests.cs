using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCommandsConsoleIsolationTests
{
    private const int Probes = 150;

    [Fact]
    public void TheCommandsWriteOnlyToTheirWritersWhileAProgramCapturesTheConsole()
    {
        const string source = """
            using System;
            using System.Threading;

            for (var i = 0; i < 150; i++)
            {
                Console.WriteLine("probe " + i);
                Thread.Sleep(2);
            }

            Console.Error.WriteLine("probe error");
            """;
        using var artifacts = new OracleArtifactFixture();
        using var work = new OraclePackWork().Prepared("off", withTree: false);
        using var gateOutput = new StringWriter();
        using var packOutput = new StringWriter();
        using var errors = new StringWriter();
        using var stop = new ManualResetEventSlim();
        var rounds = 0;
        var runner = new Thread(() => rounds = Repeat(stop, artifacts, work, (gateOutput, packOutput, errors)));

        runner.Start();
        var result = Harness.Run(source);
        stop.Set();
        runner.Join();

        var expected = string.Concat(Enumerable.Range(0, Probes).Select(i => $"probe {i}{Environment.NewLine}"));
        Assert.Equal(expected, result.Output);
        Assert.Equal("probe error" + Environment.NewLine, result.Error);
        Assert.True(rounds > 0, "the commands ran while the program was captured");
        GateAssert.Names(gateOutput.ToString(), "NativeAOT on identical to JIT on and to NativeAOT off");
        GateAssert.Names(packOutput.ToString(), "files packed");
        GateAssert.Names(errors.ToString(), "usage: oracle-pack");
    }

    private static int Repeat(
        ManualResetEventSlim stop,
        OracleArtifactFixture artifacts,
        OraclePackWork work,
        (StringWriter Gate, StringWriter Pack, StringWriter Errors) writers)
    {
        var rounds = 0;
        var variables = new Dictionary<string, string>
        {
            ["GITHUB_SHA"] = OracleArtifactFixture.Commit,
            ["NEEDS"] = OracleArtifactFixture.Healthy,
        };
        while (!stop.IsSet)
        {
            var gate = new ToolContext(writers.Gate, name => variables.GetValueOrDefault(name));
            var pack = new ToolContext(writers.Pack, name => variables.GetValueOrDefault(name));
            new OracleAotGateCommand(gate).Run([OracleArtifactFixture.Channel, artifacts.Root]);
            string[] args = ["oracle-aot", "off", "10.0.x", work.Work, work.Out("round" + rounds)];
            new OraclePackCommand(work.ProgramPath, pack).Run(args);
            Commands.Run(["oracle-pack"], writers.Errors);
            rounds++;
            Thread.Sleep(5);
        }

        return rounds;
    }
}
