using System;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class StartupSummary
{
    public static string Build(string label, string cpu, StartupTable table)
    {
        return $"### Start-up before any chain is called: {label}\n\n"
            + $"Host CPU: {cpu}. The sites are compiled in and never called. on, off: the same program with the "
            + "generator on and off. statics: no chain, only classes with the slot statics of a site. Per site: the "
            + "difference between 100 and 10 sites, divided by 90.\n\n"
            + Section("instructions of the whole process", table, cost => cost.Instructions)
            + Section("bytes allocated before the first statement", table, cost => cost.Bytes);
    }

    private static string Section(string title, StartupTable table, Func<StartupCost, long> value)
    {
        var text = new StringBuilder($"**{title}**\n\n");
        text.Append("| sites | off | on | on - off | statics |\n|---|---|---|---|---|\n");
        foreach (var sites in StartupArm.Counts)
        {
            var costs = StartupArm.All.Select(arm => value(table.At(arm, sites))).ToArray();
            text.Append($"| {sites} | {costs[0]} | {costs[1]} | {costs[1] - costs[0]} | {costs[2]} |\n");
        }

        var slopes = StartupArm.All.Select(arm => table.PerSite(arm, value)).ToArray();
        var extra = table.Extra(value);
        text.Append($"| per site | {One(slopes[0])} | {One(slopes[1])} | {One(extra)} | {One(slopes[2])} |\n\n");
        return text.Append(Share(extra, slopes[2])).ToString();
    }

    private static string Share(double extra, double statics)
    {
        return extra <= 0
            ? "A site adds nothing over System.Linq.\n\n"
            : $"The slot statics alone account for {One(100 * statics / extra)} percent of what a site adds.\n\n";
    }

    private static string One(double value)
    {
        return FixedFormat.Format(value, 1);
    }
}
