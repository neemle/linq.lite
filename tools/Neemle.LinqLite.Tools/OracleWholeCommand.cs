using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleWholeCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "oracle-whole";

    public int Run(string[] args)
    {
        return Execute(args, args.Length == 1 ? RepoRoot.Find() : "");
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 1)
        {
            throw new ToolUsage("usage: oracle-whole <out dir>");
        }

        var folder = Directory.CreateDirectory(args[0]).FullName;
        var listing = Path.Join(folder, "gen.txt");
        var errors = error ?? Console.Error;
        var call = new ProcessCall(
            "dotnet",
            ["run", "--project", Path.Join(root, "tests", "Oracle", "Gen"), "-c", "Release", "--",
                Path.Join(folder, "OracleProgram.cs"), "--ids", Path.Join(folder, "ids.txt")])
        {
            Folder = root,
            OutputFile = listing,
        };
        var result = (run ?? ProcessCalls.Run)(call);
        errors.Write(result.Errors);
        if (result.ExitCode != 0)
        {
            errors.Write(File.ReadAllText(listing));
            throw new ToolFailure($"the oracle generator failed with exit code {result.ExitCode}");
        }

        return 0;
    }
}
