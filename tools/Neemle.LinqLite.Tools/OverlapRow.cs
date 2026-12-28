using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// One figure of the overlap program: nanoseconds for one chain, System.Linq and the generated one.
internal sealed record OverlapRow(string Work, int Threads, string Phase, double Linq, double Ours)
{
    private const string Prefix = "overlap";

    public static IReadOnlyList<OverlapRow> Parse(string output)
    {
        var rows = output.Split('\n')
            .Select(line => line.Trim().Split('|'))
            .Where(parts => parts.Length == 6 && parts[0] == Prefix)
            .Select(parts => new OverlapRow(parts[1], Whole(parts[2]), parts[3], Figure(parts[4]), Figure(parts[5])))
            .ToList();
        return rows.Count > 0 ? rows : throw new ToolFailure($"the overlap program printed no figure: {output.Trim()}");
    }

    private static int Whole(string text)
    {
        return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private static double Figure(string text)
    {
        return double.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }
}
