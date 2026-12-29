using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class LedgerCells
{
    // Every cell of a family or a shape; a name the ledger does not know stays in it, for the checker to name.
    public static IEnumerable<LedgerCell> Of(Ledger ledger, LedgerFamily family)
    {
        IEnumerable<Dictionary<string, string>> cells = [new Dictionary<string, string>()];
        foreach (var dimension in ledger.Cells[family.Kind])
        {
            cells = cells.SelectMany(cell => ledger.Dimensions[dimension]
                .Select(value => new Dictionary<string, string>(cell) { [dimension] = value }));
        }

        return cells.Where(cell => Possible(cell, family.Class)).Select(cell => new LedgerCell(family.Name, cell));
    }

    public static IEnumerable<LedgerCell> Of(Ledger ledger, LedgerShape shape)
    {
        var classes = shape.Stages.Select(stage => ledger.Families
            .FirstOrDefault(family => family.Name == stage)?.Class ?? stage).ToList();
        var stages = shape.Stages.Select((stage, at) => new LedgerCell(stage, new Dictionary<string, string>
        {
            ["position"] = Position(shape.Stages, at),
            ["before"] = at == 0 ? LedgerCell.None : classes[at - 1],
            ["after"] = at == shape.Stages.Count - 1 ? LedgerCell.None : classes[at + 1],
            ["source"] = shape.Source,
            ["sink"] = shape.Sink,
            ["site"] = shape.Site,
            ["element"] = shape.Element,
        }));
        return stages.Append(new LedgerCell(shape.Sink, new Dictionary<string, string>
        {
            ["before"] = classes.Count == 0 ? LedgerCell.None : classes[^1],
            ["form"] = shape.Form,
            ["source"] = shape.Source,
            ["site"] = shape.Site,
            ["element"] = shape.Element,
        }));
    }

    private static string Position(IReadOnlyList<string> stages, int at)
    {
        var repeated = (at > 0 && stages[at - 1] == stages[at])
            || (at + 1 < stages.Count && stages[at + 1] == stages[at]);
        if (repeated)
        {
            return "repeated";
        }

        if (at == 0)
        {
            return "first";
        }

        return at == stages.Count - 1 ? "last" : "middle";
    }

    private static bool Possible(Dictionary<string, string> cell, string? own)
    {
        if (!cell.TryGetValue("position", out var position))
        {
            return true;
        }

        var before = cell["before"] != LedgerCell.None;
        var after = cell["after"] != LedgerCell.None;
        return position switch
        {
            "first" => !before,
            "middle" => before && after,
            "last" => before && !after,
            "repeated" => cell["before"] == own || cell["after"] == own,
            _ => true,
        };
    }
}
