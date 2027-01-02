using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class InstrSummary
{
    public static string Build(string sdk, IReadOnlyList<LegManifest> legs, IReadOnlyList<ScenarioMeasure> rows)
    {
        var calls = legs[0].Calls;
        var text = new StringBuilder(Header(sdk, legs, calls));
        foreach (var row in rows)
        {
            text.Append(Row(row, calls)).Append('\n');
        }

        text.Append(Startup(rows));
        text.Append("\nRaw Ir of every run, net = (N Ir - N=0 Ir) / N (scenario, generator-binary, N=0, N):\n\n");
        foreach (var row in rows)
        {
            text.Append(RawLines(row, calls));
        }

        foreach (var row in rows.Where(r => r.Gated && JitInformational.Contains(r.Name)))
        {
            text.Append(JitNote(row));
        }

        return text.ToString();
    }

    public static string NotStrictlyBetter(
        string sdk, IEnumerable<ScenarioMeasure> rows, long calls, string? architecture)
    {
        var jit = NotBetter.Platform("JIT", architecture);
        var aot = NotBetter.Platform("NativeAOT", architecture);
        var pairs = rows.SelectMany(row => new ShapePair[]
        {
            new(row.Name, jit, row.NetOf(InstrBinaries.OffJit), row.NetOf(InstrBinaries.OnJit), calls),
            new(row.Name, aot, row.NetOf(InstrBinaries.OffAot), row.NetOf(InstrBinaries.OnAot), calls),
        });
        return NotBetter.Instructions(sdk, pairs);
    }

    public static string Row(ScenarioMeasure row, long calls)
    {
        var cells = string.Join(" | ", row.Runs.Select(r => FixedFormat.Format(r.Net / (double)calls, 1)));
        var off = row.NetOf(InstrBinaries.OffAot);
        var ratio = off > 0 ? row.NetOf(InstrBinaries.OnAot) / (double)off : 0;
        return $"| {row.Name} | {row.Mark} | {cells} | {FixedFormat.Format(ratio, 3)} |";
    }

    public static string Distinct(IReadOnlyList<LegManifest> legs, Func<LegManifest, string> value)
    {
        var groups = legs.GroupBy(value).ToList();
        if (groups.Count == 1)
        {
            return groups[0].Key;
        }

        return string.Join("; ", groups.Select(g => $"{g.Key} (legs {Indexes(g)})"));
    }

    private static string Indexes(IEnumerable<LegManifest> legs)
    {
        var indexes = legs.Select(l => l.Index).Order();
        return string.Join(", ", indexes);
    }

    // The N=0 run starts the demo and calls no chain, so it is what the process costs before any chain.
    private static string Startup(IReadOnlyList<ScenarioMeasure> rows)
    {
        var figures = rows.Take(1).SelectMany(row => row.Runs).Select(run => $"{run.Binary} {run.Baseline}");
        return $"\nStart-up, Ir of a run that calls no chain, not gated here: {string.Join(", ", figures)}\n";
    }

    private static string RawLines(ScenarioMeasure row, long calls)
    {
        var text = new StringBuilder();
        foreach (var run in row.Runs)
        {
            text.Append($"    {row.Name} {run.Binary} N=0 Ir={run.Baseline} N={calls} Ir={run.Total}\n");
        }

        return text.ToString();
    }

    private static string JitNote(ScenarioMeasure row)
    {
        return JitRule.Worse(row)
            ? $"\nInformational, JIT on above off, {JitInformational.Reason}: {row.Name}\n"
            : $"\nJIT on not above off, the scenario can leave the JIT informational list: {row.Name}\n";
    }

    private static string Header(string sdk, IReadOnlyList<LegManifest> legs, long calls)
    {
        var cpu = Distinct(legs, l => l.Cpu);
        var valgrind = Distinct(legs, l => l.Valgrind);
        return $"### {sdk}: instructions per call, cachegrind Ir, net of the N=0 run, N={calls} calls\n\n"
            + $"Host CPU: {cpu}. Instrument: {valgrind}, --cache-sim=no, Ir from the I refs line. "
            + "JIT untiered (DOTNET_TieredCompilation=0, DOTNET_ReadyToRun=0), gated like NativeAOT except the "
            + "scenarios of the JIT informational list; the rows of the instruction warning list only warn. "
            + "NativeAOT: the static musl binary of the "
            + "scratch image on the host; both builds use the speed-optimised System.Linq the package sets. "
            + "On versus off is compared only inside one leg of this run.\n\n"
            + "| scenario | gate | off JIT | on JIT | off NativeAOT | on NativeAOT | on/off NativeAOT |\n"
            + "|---|---|---|---|---|---|---|\n";
    }
}
