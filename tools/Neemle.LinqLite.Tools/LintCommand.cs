using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class LintCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? output = null,
    TextWriter? error = null) : ICommand
{
    private static readonly string[] ShellFolders = ["scripts", ".githooks"];

    private static readonly string[] Conflicts =
    [
        "-nI", "-E", "^(" + new string('<', 7) + "|" + new string('=', 7) + "$|" + new string('>', 7) + ")",
    ];

    private static readonly string[] Chains =
    [
        "-nIE",
        "-e", """
        "[^"]*\.(Where|Select)\([^"]*\)\.[A-Z][A-Za-z]*\(
        """,
        "-e", """
        "[A-Za-z_][^"]*\.(Append|Prepend|Concat)\([^"]*\)\.[A-Z][A-Za-z]*\(
        """,
        "--", ".", ":!tests/Integration", ":!tests/Allocation", ":!samples/Demo", ":!docs", ":!*.md",
    ];

    public string Name => "lint";

    private TextWriter Errors => error ?? Console.Error;

    public int Run(string[] args)
    {
        return Execute(RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var shell = ShellFolders
            .Select(folder => Path.Join(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder).Order(StringComparer.Ordinal));
        foreach (var file in shell)
        {
            if (!Passes("bash", ["-n", file]) || !Passes("shellcheck", [file]))
            {
                return 1;
            }
        }

        if (new CheckWorkflowCommand(Errors).Execute(root) != 0)
        {
            return 1;
        }

        return Clean(root, Conflicts, "committed merge conflict markers")
            && Clean(root, Chains, "chain literals outside the generated oracle source, tests/Integration, "
                + "tests/Allocation and samples/Demo")
            ? 0
            : 1;
    }

    private bool Passes(string file, string[] arguments)
    {
        return Call(new ProcessCall(file, arguments) { Inherited = true }).ExitCode == 0;
    }

    private bool Clean(string root, IEnumerable<string> search, string problem)
    {
        var found = Call(new ProcessCall("git", ["-C", root, "grep", .. search]));
        if (found.ExitCode == 1)
        {
            return true;
        }

        if (found.ExitCode != 0)
        {
            throw new ToolFailure($"lint: git grep failed: {found.Errors.Trim()}");
        }

        (output ?? Console.Out).Write(found.Output);
        Errors.WriteLine(problem);
        return false;
    }

    private ProcessResult Call(ProcessCall call)
    {
        return (run ?? ProcessCalls.Run)(call);
    }
}
