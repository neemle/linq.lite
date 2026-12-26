using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class StrictLegCommand(ToolContext? context = null) : ICommand
{
    public string Name => "strict-leg";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolUsage("usage: strict-leg <index>/<count> <out dir>");
        }

        var tool = context ?? ToolContext.Process;
        var shard = ShardSpec.Parse(args[0]);
        var root = RepoRoot.Find();
        var version = DemoVersionCommand.Find(root)
            ?? throw new ToolUsage("expected one Neemle.LinqLite nupkg in artifacts");
        var work = Directory.CreateTempSubdirectory("strict-");
        try
        {
            var manifest = Measure(root, work.FullName, version, shard, tool);
            var written = ManifestFiles.Write(args[1], $"strict-{shard.Index}.json", manifest);
            tool.Output.WriteLine($"wrote {written}");
            return 0;
        }
        finally
        {
            work.Delete(true);
        }
    }

    private static StrictManifest Measure(string root, string work, string version, ShardSpec shard, ToolContext tool)
    {
        var pairs = new StrictBuild(root, work, ProcessCalls.Run).Pairs(version);
        var meter = new StrictMeter(work, ProcessCalls.Run);
        var shortest = meter.Call(pairs[0].Off, ["--list"])
            .Select(line => line.Split(' '))
            .ToDictionary(words => words[0], words => int.Parse(words[1], CultureInfo.InvariantCulture));
        var names = LegSplit.Names(shortest.Keys.ToList(), shard);
        var outcomes = StrictReports.Outcomes(pairs[0].On.Log, StrictShapes.Read(root), names);
        var taken = outcomes.Where(outcome => outcome.Taken).Select(outcome => outcome.Shape).ToList();
        tool.Output.WriteLine($"{names.Count} shapes in this leg, {taken.Count} taken by the generator");
        var points = taken.SelectMany(shape => StrictLength.All
                .Where(length => length.Length >= shortest[shape])
                .Select(length => (Shape: shape, Length: length)))
            .ToList();
        var rows = pairs.SelectMany(pair => Rows(pair, meter, points, tool)).ToList();
        return new StrictManifest(shard.Index, shard.Count, outcomes, rows);
    }

    private static IReadOnlyList<StrictRow> Rows(
        StrictPair pair, StrictMeter meter, List<(string Shape, StrictLength Length)> points, ToolContext tool)
    {
        var off = meter.Bytes(pair.Off);
        var on = meter.Bytes(pair.On);
        var jobs = InstrJobs.From(tool.Variable("INSTR_JOBS"));
        tool.Output.WriteLine($"{pair.Runtime}: {points.Count} points, {jobs} at a time");
        return ParallelOrdered.Map(points, jobs, (point, index) =>
        {
            var (shape, length) = point;
            var before = meter.Instructions(pair.Off, shape, length, $"cg-{pair.Runtime}-{index}");
            var after = meter.Instructions(pair.On, shape, length, $"cg-{pair.Runtime}-{index}");
            var key = (shape, length.Length);
            var same = before.Output == after.Output && off[key].Result == on[key].Result;
            return new StrictRow(shape, pair.Runtime, length.Length, off[key].Bytes, on[key].Bytes,
                before.Ir, after.Ir, length.Calls, same);
        });
    }
}
