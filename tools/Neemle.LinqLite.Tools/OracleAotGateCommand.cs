using System;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleAotGateCommand : ICommand
{
    public string Name => "oracle-aot-gate";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: oracle-aot-gate <channel> <artifact dir>");
        }

        var commit = Environment.GetEnvironmentVariable("GITHUB_SHA");
        if (string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("GITHUB_SHA is not set");
        }

        OracleAotGate.Run(args[0], args[1], commit, Environment.GetEnvironmentVariable("NEEDS"), StepSummary.Publish);
        return 0;
    }
}
