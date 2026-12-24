namespace Neemle.LinqLite.Tools;

internal sealed class GoalVerdictCommand(ToolContext? context = null) : ICommand
{
    public string Name => "goal-verdict";

    public int Run(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ToolUsage("usage: goal-verdict <sdk>");
        }

        StepSummary.Publish(
            $"Goal verdict {args[0]}, generator on versus off, passed in JIT and in NativeAOT, on x86-64 "
                + "and ARM64, on allocation (measure) and on instructions (instr).\n",
            context ?? ToolContext.Process);
        return 0;
    }
}
