using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal sealed class LedgerCheckCommand(ToolContext? context = null) : ICommand
{
    public string Name => "ledger-check";

    public int Run(string[] args)
    {
        if (args.Length > 1)
        {
            throw new ToolUsage("usage: ledger-check [repository root]");
        }

        return Execute(args.Length == 1 ? args[0] : RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var tool = context ?? ToolContext.Process;
        var ledger = Ledger.Read(root);
        var program = StrictShapes.Read(root).Select(method => method.Name).ToList();
        var problems = LedgerChecker.Problems(ledger, LedgerChecker.Operators(root), program);
        var text = new StringBuilder("### Completeness ledger\n\n");
        if (problems.Count > 0)
        {
            text.Append(string.Join('\n', problems.Select(problem => $"- {problem.Safe()}"))).Append('\n');
            StepSummary.Publish(text.ToString(), tool);
            return StrictGate.Required(tool) ? 1 : 0;
        }

        text.Append("| family | cells | generated | refused | not built | done |\n|---|---|---|---|---|---|\n");
        foreach (var count in LedgerCounts.Of(ledger))
        {
            text.Append($"| {count.Family} | {count.Cells} | {count.Generated} | {count.Refused} "
                + $"| {count.NotBuilt} | {(count.Done ? "yes" : "no")} |\n");
        }

        StepSummary.Publish(text.ToString(), tool);
        return 0;
    }
}
