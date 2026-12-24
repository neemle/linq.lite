using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class CheckAotSizeCommand(ToolContext? context = null, TextWriter? error = null) : ICommand
{
    public string Name => "check-aot-size";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            (error ?? Console.Error).WriteLine("usage: check-aot-size <channel> <log>");
            return 2;
        }

        if (!File.Exists(args[1]))
        {
            throw new ToolFailure($"check-aot-size: no log {args[1]}");
        }

        var channel = args[0].EndsWith(".x", StringComparison.Ordinal) ? args[0][..^2] : args[0];
        var lines = File.ReadAllLines(args[1]);
        var off = Bytes(lines, $"{channel} off:", args[1]);
        var on = Bytes(lines, $"{channel} on:", args[1]);
        if (off == 0)
        {
            throw new ToolFailure($"{channel} off: bytes=0 in {args[1]}, there is no ratio to print");
        }

        StepSummary.Publish(Table(channel, off, on), context ?? ToolContext.Process);
        return 0;
    }

    private static long Bytes(IEnumerable<string> lines, string prefix, string log)
    {
        var values = lines
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .SelectMany(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(word => word.StartsWith("bytes=", StringComparison.Ordinal))
            .Select(word => word["bytes=".Length..])
            .ToList();
        return values.Count == 1 && long.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n
            : throw new ToolFailure($"{prefix} no single bytes= value in {log}");
    }

    private static string Table(string channel, long off, long on)
    {
        var ratio = ((double)on / off).ToString("F4", CultureInfo.InvariantCulture);
        return $"### {channel}: static NativeAOT binary size in bytes (size-optimised, musl)\n\n"
            + "| generator off | generator on | on/off |\n|---|---|---|\n"
            + string.Create(CultureInfo.InvariantCulture, $"| {off} | {on} | {ratio} |\n");
    }
}
