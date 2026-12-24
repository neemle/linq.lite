using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

// One compilation of the whole oracle program takes nearly all of the runner's memory; swap is the headroom.
internal sealed class AddSwapCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    Func<long>? free = null,
    TextWriter? output = null) : ICommand
{
    private const long Gigabyte = 1L << 30;

    private const long Wanted = 16;

    private const string Swap = "/swap-tests";

    private static readonly string[][] Steps =
    [
        ["fallocate", "-l", "8G", Swap], ["chmod", "600", Swap], ["mkswap", Swap], ["swapon", Swap],
    ];

    public string Name => "add-swap";

    public int Run(string[] args)
    {
        if (args.Length != 0)
        {
            throw new ToolUsage("usage: add-swap");
        }

        var processes = run ?? ProcessCalls.Run;
        Add(processes, output ?? Console.Out);
        ProcessCalls.Require(processes, "free", "-h");
        return 0;
    }

    private void Add(Func<ProcessCall, ProcessResult> processes, TextWriter target)
    {
        var bytes = (free ?? (() => new DriveInfo("/").AvailableFreeSpace))();
        var gigabytes = (bytes + Gigabyte - 1) / Gigabyte;
        target.WriteLine($"free disk on /: {gigabytes} GB");
        if (gigabytes < Wanted)
        {
            target.WriteLine($"::warning::{gigabytes} GB free on /, the 8 GB swap file is left out");
            return;
        }

        foreach (var step in Steps)
        {
            ProcessCalls.Require(processes, "sudo", step);
        }
    }
}
