namespace Neemle.LinqLite.Tools;

internal sealed class OracleAotGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "oracle-aot-gate";

    public int Run(string[] args)
    {
        if (args.Length is not (2 or 4))
        {
            throw new ToolFailure("usage: oracle-aot-gate <channel> <artifact dir> "
                + "[<gen file of the unsharded generator> <record id file of the unsharded generator> "
                + "| --shard <index>/<count>]");
        }

        var tool = context ?? ToolContext.Process;
        var input = args.Length == 4 && args[2] == "--shard"
            ? OracleGateInput.From(args[..2], tool) with { Only = ShardSpec.Parse(args[3]) }
            : OracleGateInput.From(args, tool);
        OracleAotGate.Run(input, text => StepSummary.Publish(text, tool));
        return 0;
    }
}
