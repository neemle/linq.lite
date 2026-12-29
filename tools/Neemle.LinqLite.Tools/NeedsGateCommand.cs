namespace Neemle.LinqLite.Tools;

// The gate of a set of legs: one failed, cancelled or skipped job that this job needs turns it red.
internal sealed class NeedsGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "needs-gate";

    public int Run(string[] args)
    {
        if (args.Length != 0)
        {
            throw new ToolUsage("usage: needs-gate, with the results of the needed jobs in NEEDS");
        }

        var tool = context ?? ToolContext.Process;
        var failed = NeedsResults.NotSuccessful(tool.Variable("NEEDS"));
        if (failed.Count > 0)
        {
            throw new ToolFailure($"not every needed job succeeded: {string.Join("; ", failed)}");
        }

        tool.Output.WriteLine("every needed job succeeded");
        return 0;
    }
}
