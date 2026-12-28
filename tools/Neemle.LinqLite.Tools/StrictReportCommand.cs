using System.IO;

namespace Neemle.LinqLite.Tools;

// Report only, or with the switch on a failing job for a failing row or a ledger problem.
internal sealed class StrictReportCommand(ToolContext? context = null) : ICommand
{
    public string Name => "strict-report";

    public int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ToolUsage("usage: strict-report <sdk> <manifest dir> <architecture> <out dir>");
        }

        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        var tool = context ?? ToolContext.Process;
        var legs = Directory.Exists(args[1]) ? ManifestFiles.ReadAll<StrictManifest>(args[1], "strict-*.json") : [];
        if (legs.Count == 0)
        {
            throw new ToolFailure($"no leg manifest in {args[1]}");
        }

        var verdict = StrictVerdict.Of(Ledger.Read(root), legs);
        var required = StrictGate.Required(tool);
        var heading = $"{args[0].Safe()} {args[2].Safe()} ({(required ? "required" : "report only")})";
        StepSummary.Publish(StrictSummary.Markdown(heading, verdict), tool);
        Directory.CreateDirectory(args[3]);
        File.WriteAllText(Path.Join(args[3], $"strict-{args[0]}-{args[2]}.tsv"), StrictSummary.Table(verdict));
        return required && !verdict.Passes ? 1 : 0;
    }
}
