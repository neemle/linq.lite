using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Reads the optimized generator-on image an oracle leg built: red on every allocation no named exception allows.
internal sealed class AllocGateCommand(ExceptionList? exceptions = null, ToolContext? context = null) : ICommand
{
    public const string GeneratedSpace = "Neemle.LinqLite.Generated";

    public const string ChainTable = "chains.txt";

    // The case list of a leg, kept beside its image so that a run can be read without its log.
    private const string Findings = "alloc-findings.txt";

    public string Name => "alloc-gate";

    public int Run(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ToolFailure("usage: alloc-gate <oracle work dir>");
        }

        var tool = context ?? ToolContext.Process;
        var image = Required(Path.Join(args[0], OracleArtifacts.On, "bin", "Run.dll"));
        var chains = File.ReadAllLines(Required(Path.Join(args[0], ChainTable))).Select(ListedChain.Parse).ToList();
        if (chains.Count == 0)
        {
            throw new ToolFailure($"{ChainTable} lists no chain");
        }

        var reading = ChainReading.Of([.. File.ReadAllBytes(image)], GeneratedSpace, chains);
        var verdict = AllocationVerdict.Of(reading, exceptions ?? AllocationExceptions.All);
        ManifestFiles.Write(args[0], OracleArtifacts.Alloc, new AllocationLeg(chains.Count, verdict.Matches));
        File.WriteAllText(Path.Join(args[0], Findings), verdict.Text);
        tool.Output.WriteLine($"alloc-gate: {chains.Count} chains, {reading.Sites.Length} sites read");
        return verdict.Clean ? 0 : throw new ToolFailure(verdict.Text);
    }

    private static string Required(string path)
    {
        return File.Exists(path) ? path : throw new ToolFailure($"alloc-gate: {path.Safe()} is missing");
    }
}
