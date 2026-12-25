using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

// The table of the build costs and its gates; only counts and bytes are gated, a time is information.
internal static class BuildCostTable
{
    public static string Render(IReadOnlyList<BuildCostRow> rows, long package, long task)
    {
        var text = new StringBuilder("## Build costs of the query patch step\n\n");
        text.Append("| project | step | ran clean/no-op/edit | assembly bytes | methods | attributes | query links "
            + "| elapsed (information only) |\n|---|---|---|---|---|---|---|---|\n");
        foreach (var row in rows)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {row.Project} | {(row.Step ? "on" : "off")} | ")
                .Append(CultureInfo.InvariantCulture, $"{row.RanOnClean}/{row.RanOnNoOp}/{row.RanOnEdit} | ")
                .Append(CultureInfo.InvariantCulture, $"{row.Bytes} | {row.Methods} | {row.Attributes} | ")
                .Append(CultureInfo.InvariantCulture, $"{row.Records} | {row.Times} |\n");
        }

        foreach (var (on, off) in Pairs(rows).Where(pair => pair.On.Records > 0))
        {
            var perLink = (on.Bytes - off.Bytes) / on.Records;
            text.Append(CultureInfo.InvariantCulture, $"\n{on.Project}: {perLink} assembly bytes per query link.");
        }

        text.Append(CultureInfo.InvariantCulture, $"\nPackage: {package} bytes; task assembly in it: {task} bytes.\n");
        return text.ToString();
    }

    public static IEnumerable<string> Problems(IReadOnlyList<BuildCostRow> rows)
    {
        foreach (var row in rows.Where(row => !Runs(row)))
        {
            yield return $"build costs: {row.Project}, step {(row.Step ? "on" : "off")}: the step must run once per "
                + "compile and not on a build that compiles nothing";
        }

        foreach (var row in rows.Where(row => !row.Step && row.Records != 0))
        {
            yield return $"build costs: {row.Project}: {row.Records} query records with the step off";
        }

        foreach (var (on, off) in Pairs(rows).Where(pair => pair.On.Records == 0 && pair.On.Sha256 != pair.Off.Sha256))
        {
            yield return $"build costs: {on.Project} has no query and its assembly differs with the step on "
                + $"({on.Bytes} against {off.Bytes} bytes)";
        }
    }

    private static bool Runs(BuildCostRow row) =>
        row.RanOnClean == row.Step && !row.RanOnNoOp && row.RanOnEdit == row.Step;

    private static IEnumerable<(BuildCostRow On, BuildCostRow Off)> Pairs(IReadOnlyList<BuildCostRow> rows) =>
        rows.Where(row => row.Step)
            .Select(on => (on, rows.Single(off => !off.Step && off.Project == on.Project)));
}
