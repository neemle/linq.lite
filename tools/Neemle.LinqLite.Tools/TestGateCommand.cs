using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class TestGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "test-gate";

    public int Run(string[] args)
    {
        if (args.Length < 3)
        {
            throw new ToolFailure("usage: test-gate <channel> <manifest dir> <project> [<project> ...]");
        }

        var tool = context ?? ToolContext.Process;
        var failed = NeedsResults.NotSuccessful(tool.Variable("NEEDS"));
        if (failed.Count > 0)
        {
            throw new ToolFailure($"not every needed job succeeded: {string.Join("; ", failed)}");
        }

        if (!Directory.Exists(args[1]))
        {
            throw new ToolFailure("the manifest directory does not exist");
        }

        var projects = args[2..].Distinct().ToList();
        var manifests = ManifestFiles.ReadAll<ShardManifest>(args[1], ShardFiles.ManifestPattern);
        StepSummary.Publish(ShardGateSummary.Text(args[0], projects, manifests), tool);
        var problems = ShardGate.Problems(args[0], projects, manifests);
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems.Select(p => $"FAIL {p}")));
        }

        return 0;
    }
}
