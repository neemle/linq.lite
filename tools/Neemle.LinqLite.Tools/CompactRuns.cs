using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class CompactRuns(string folder, IReadOnlyList<string> names, NativeDemo demo)
{
    private static readonly string[] Printed =
    [
        "gcmode concurrent=False server=False", $"context {OracleArtifacts.Switch}=True",
    ];

    public IReadOnlyList<CompactRow> Rows()
    {
        var off = Lines(OracleArtifacts.Off);
        var on = Lines(OracleArtifacts.On);
        return off.Zip(on, Row).ToList();
    }

    private static CompactRow Row(string off, string on)
    {
        return new CompactRow(
            AllocRuns.Column(off, 0), AllocRuns.Number(off), AllocRuns.Column(off, 2), AllocRuns.Number(on));
    }

    private List<string> Lines(string mode)
    {
        var label = $"compact, generator {mode}";
        var errors = Path.Join(folder, mode, "measure.err");
        demo.Measure(Path.Join(folder, mode, "Demo"), errors, label);
        var all = File.ReadAllLines(errors);
        if (Array.Find(Printed, line => !all.Contains(line)) is { } absent)
        {
            throw new ToolFailure($"{label}: the run did not print: {absent}");
        }

        var lines = all.Where(line => !AllocRuns.Note(line)).ToList();
        return lines.Select(line => AllocRuns.Column(line, 0)).SequenceEqual(names)
            ? lines
            : throw new ToolFailure($"{label}: scenarios differ from expected.txt");
    }
}
