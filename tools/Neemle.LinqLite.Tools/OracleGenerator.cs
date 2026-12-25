using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleGenerator(
    string root, Func<ProcessCall, ProcessResult> run, TextWriter output, TextWriter error)
{
    public string[] Run(string? shard, string work)
    {
        List<string> arguments = ["run", "--project", Path.Join(root, "tests", "Oracle", "Gen"), "-c", "Release", "--"];
        arguments.AddRange(["--chains", Path.Join(work, AllocGateCommand.ChainTable)]);
        if (shard is not null)
        {
            arguments.AddRange(["--shard", shard]);
        }

        var result = run(new ProcessCall("dotnet", arguments));
        error.Write(result.Errors);
        var lines = result.Output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        if (result.ExitCode != 0)
        {
            Show(lines, error, "coverage", "sampling");
            throw new ToolFailure($"the oracle generator failed with exit code {result.ExitCode}");
        }

        File.WriteAllText(Path.Join(work, "gen.txt"), string.Join('\n', lines) + "\n");
        return lines;
    }

    public void Summary(string[] lines)
    {
        Show(lines, output, "coverage", "sampling", "mode");
    }

    private static void Show(string[] lines, TextWriter target, params string[] starts)
    {
        foreach (var line in lines.Where(line => starts.Any(start => line.StartsWith(start, StringComparison.Ordinal))))
        {
            target.WriteLine(line);
        }
    }
}
