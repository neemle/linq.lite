namespace Neemle.LinqLite.Tools;

internal sealed class OracleAotGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "oracle-aot-gate";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: oracle-aot-gate <channel> <artifact dir>");
        }

        var tool = context ?? ToolContext.Process;
        var commit = tool.Variable("GITHUB_SHA");
        if (string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("GITHUB_SHA is not set");
        }

        OracleAotGate.Run(args[0], args[1], commit, tool.Variable("NEEDS"), text => StepSummary.Publish(text, tool));
        return 0;
    }
}
