using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class OraclePackCommand(string? program = null, ToolContext? context = null) : ICommand
{
    public string Name => "oracle-pack";

    public int Run(string[] args)
    {
        if (args.Length != 5)
        {
            throw new ToolFailure("usage: oracle-pack <kind> <mode> <channel> <work dir> <out dir>");
        }

        var tool = context ?? ToolContext.Process;
        var commit = tool.Variable("GITHUB_SHA");
        if (string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("GITHUB_SHA is not set");
        }

        var source = program ?? Path.Join(RepoRoot.Find(), "tests", "Oracle", "Out", "OracleProgram.cs");
        var identity = new ArtifactIdentity(args[0], args[2], args[1], commit);
        var manifest = OraclePacker.Pack(identity, args[3], args[4], source);
        tool.Output.WriteLine($"{identity.Slot.Safe()} {identity.Channel.Safe()}: {manifest.Files.Count} files packed");
        foreach (var file in manifest.Files)
        {
            tool.Output.WriteLine($"  {file.Path} {file.Bytes} bytes");
        }

        return 0;
    }
}
