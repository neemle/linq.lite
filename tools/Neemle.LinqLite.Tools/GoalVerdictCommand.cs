namespace Neemle.LinqLite.Tools;

// The goal verdict of a channel: what passed, and which instruction comparisons were excused from that pass.
internal sealed class GoalVerdictCommand(ToolContext? context = null) : ICommand
{
    public string Name => "goal-verdict";

    public int Run(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ToolUsage("usage: goal-verdict <sdk>");
        }

        StepSummary.Publish(Passed(args[0]) + Excused(), context ?? ToolContext.Process);
        return 0;
    }

    private static string Passed(string sdk) =>
        $"Goal verdict {sdk}, generator on versus off, passed in JIT and in NativeAOT, on x86-64 and ARM64, on "
        + "allocation (measure) and on instructions (instr), except the instruction comparisons excused below.\n";

    private static string Excused() =>
        $"- More instructions with the generator on only warn for: {string.Join("; ", InstrWarnings.Entries)}. "
        + $"These are {InstrWarnings.Reason}.\n"
        + "- More instructions only warn for every row of the compact System.Linq pair (demo-compact).\n"
        + $"- The rows of the JIT informational list are excused in untiered JIT: {JitInformational.Reason}.\n";
}
