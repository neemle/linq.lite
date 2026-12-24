using System;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class InstallValgrindCommand(Func<ProcessCall, ProcessResult>? run = null) : ICommand
{
    public string Name => "install-valgrind";

    public int Run(string[] args)
    {
        if (args.Length != 1 || !Regex.IsMatch(args[0], @"\A[0-9][0-9A-Za-z.+:~-]*\z"))
        {
            throw new ToolUsage("usage: install-valgrind <apt version>");
        }

        var processes = run ?? ProcessCalls.Run;
        ProcessCalls.Require(processes, "sudo", "apt-get", "update");
        ProcessCalls.Require(processes, "sudo", "apt-get", "install", "-y", $"valgrind={args[0]}");
        ProcessCalls.Require(processes, "valgrind", "--version");
        ProcessCalls.Require(processes, "lscpu");
        return 0;
    }
}
