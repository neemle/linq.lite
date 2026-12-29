using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

// The git hook's shebang line calls this command; the hook's own path arrives as an argument and is not read.
internal sealed class PreCommitCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? output = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "pre-commit";

    public int Run(string[] args)
    {
        return Execute(RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var code = new LintCommand(run, output, error).Execute(root);
        return code != 0 ? code : new StyleCommand(run).Execute(root);
    }
}
