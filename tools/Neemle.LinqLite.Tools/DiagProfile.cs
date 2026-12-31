// Diagnostic only: instructions per call of each function, generator off against on, for chosen rows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class DiagProfile
{
    private const int Top = 16;

    public static IReadOnlyList<string> Run(
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> wanted,
        int calls)
    {
        return ParallelOrdered.Map(
            wanted, Environment.ProcessorCount, (item, _) => Row(binaries, item[0], item[1], calls));
    }

    private static string Row(IReadOnlyList<InstrBinary> binaries, string row, string kind, int calls)
    {
        var off = PerCall(binaries.Single(binary => binary.Label == "off-" + kind), row, calls);
        var on = PerCall(binaries.Single(binary => binary.Label == "on-" + kind), row, calls);
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"PROFILE {row} {kind}: off {off.Values.Sum():F1}");
        text.Append(CultureInfo.InvariantCulture, $" on {on.Values.Sum():F1}\n");
        Side(text, $"PROFILE {row} {kind} off", off);
        Side(text, $"PROFILE {row} {kind} on", on);
        return text.ToString();
    }

    private static void Side(StringBuilder text, string label, Dictionary<string, double> costs)
    {
        foreach (var (name, cost) in costs.OrderByDescending(pair => pair.Value).Take(Top))
        {
            var shown = name.Length > 230 ? name[..230] : name;
            text.Append(CultureInfo.InvariantCulture, $"{label} {cost,9:F2} {shown}\n");
        }
    }

    private static Dictionary<string, double> PerCall(InstrBinary binary, string row, int calls)
    {
        var folder = Directory.CreateTempSubdirectory("diag-cg-").FullName;
        var none = DiagCallgrind.Costs(binary, row, 0, Path.Join(folder, "none"));
        var full = DiagCallgrind.Costs(binary, row, calls, Path.Join(folder, "full"));
        return full.Keys.Union(none.Keys).ToDictionary(
            name => name,
            name => (double)(full.GetValueOrDefault(name) - none.GetValueOrDefault(name)) / calls);
    }
}
