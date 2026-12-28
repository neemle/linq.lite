using System;

namespace Neemle.LinqLite.Tools;

internal sealed class StyleCommand(Func<ProcessCall, ProcessResult>? run = null) : ICommand
{
    public string Name => "style";

    public int Run(string[] args)
    {
        return Execute(RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var solution = System.IO.Path.Join(root, "LinqLite.slnx");
        var call = new ProcessCall("dotnet", ["format", solution, "--verify-no-changes"]) { Inherited = true };
        return (run ?? ProcessCalls.Run)(call).ExitCode;
    }
}
