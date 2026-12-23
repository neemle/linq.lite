using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The effective GC mode of the four measure runs, each in a stderr file of its own, so a mode line is never counted for
// another run. A run passes only when its file holds the intended line exactly once; an absent file holds nothing.
internal sealed class GcModeCheckCommand : ICommand
{
    private const string Intended = "gcmode concurrent=False server=False";

    private static readonly (string File, string Run)[] Runs =
    [
        ("jit-off.err", "JIT, generator off"),
        ("jit-on.err", "JIT, generator on"),
        ("aot-off.err", "NativeAOT, generator off"),
        ("aot-on.err", "NativeAOT, generator on"),
    ];

    public string Name => "gcmode-check";

    public int Run(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ToolFailure("usage: gcmode-check <dir>");
        }

        var problems = Runs.Select(r => Problem(Path.Join(args[0], r.File), r.Run)).OfType<string>().ToList();
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems));
        }

        return 0;
    }

    private static string? Problem(string file, string run)
    {
        var lines = File.Exists(file) ? File.ReadLines(file) : [];
        var found = lines.Where(line => line.StartsWith("gcmode ", StringComparison.Ordinal)).ToList();
        if (found is [Intended])
        {
            return null;
        }

        var shown = found.Count == 0 ? "nothing" : string.Join(" | ", found.Select(line => line.Safe()));
        return $"{run}: expected {Intended} exactly once, found: {shown}";
    }
}
