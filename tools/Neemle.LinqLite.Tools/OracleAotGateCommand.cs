namespace Neemle.LinqLite.Tools;

internal sealed class OracleAotGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "oracle-aot-gate";

    public int Run(string[] args)
    {
        if (args.Length is not (2 or 4))
        {
            throw new ToolFailure("usage: oracle-aot-gate <channel> <artifact dir> "
                + "[<gen file of the unsharded generator> <record id file of the unsharded generator>]");
        }

        var tool = context ?? ToolContext.Process;
        OracleAotGate.Run(OracleGateInput.From(args, tool), text => StepSummary.Publish(text, tool));
        return 0;
    }
}
