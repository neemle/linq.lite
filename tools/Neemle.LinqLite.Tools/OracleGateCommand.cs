namespace Neemle.LinqLite.Tools;

internal sealed class OracleGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "oracle-gate";

    public int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ToolFailure("usage: oracle-gate <channel> <artifact dir> "
                + "<gen file of the unsharded generator> <record id file of the unsharded generator>");
        }

        var tool = context ?? ToolContext.Process;
        OracleJitGate.Run(OracleGateInput.From(args, tool), text => StepSummary.Publish(text, tool));
        return 0;
    }
}
