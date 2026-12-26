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
            + "generator on and off. statics: no chain, only classes with the slot statics of a site. single: only "
            + "classes with one reference static. shapes: every site has a shape of its own. generic: every site is "
            + "inside a generic method. Per site: the difference between 100 and 10 sites, divided by 90.\n\n"
            + Section("instructions of the whole process", table, cost => cost.Instructions)
            + Section("bytes allocated before the first statement", table, cost => cost.Bytes);
    }

    private static string Section(string title, StartupTable table, Func<StartupCost, long> value)
    {
        var text = new StringBuilder($"**{title}**\n\n");
        text.Append("| sites |" + string.Concat(StartupArm.All.Select(arm => $" {arm.Name} |")) + "\n");
        text.Append("|---|" + string.Concat(StartupArm.All.Select(_ => "---|")) + "\n");
        foreach (var sites in StartupArm.Counts)
        {
            var costs = StartupArm.All.Select(arm => $" {value(table.At(arm, sites))} |");
            text.Append($"| {sites} |" + string.Concat(costs) + "\n");
        }

        var slopes = StartupArm.All.Select(arm => $" {One(table.PerSite(arm, value))} |");
        text.Append("| per site |" + string.Concat(slopes) + "\n\n");
        return text.Append(Over(table, value)).ToString();
    }

    private static string Over(StartupTable table, Func<StartupCost, long> value)
    {
        var shapes = table.Over(StartupArm.ShapesOn, StartupArm.ShapesOff, value);
        var generic = table.Over(StartupArm.GenericOn, StartupArm.GenericOff, value);
        return $"A site adds over System.Linq: {One(table.Extra(value))} in one shared shape, {One(shapes)} in a "
            + $"shape of its own, {One(generic)} in a generic method. A class with one reference static costs "
            + $"{One(table.PerSite(StartupArm.Single, value))}, one with the slot statics of a site "
            + $"{One(table.PerSite(StartupArm.Statics, value))}.\n\n";
    }

    private static string One(double value)
    {
        return FixedFormat.Format(value, 1);
    }
}
