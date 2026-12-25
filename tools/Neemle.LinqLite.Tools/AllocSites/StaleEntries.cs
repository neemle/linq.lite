using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// An entry is stale when a terminal or a shape it names matched no site in the part of the cells that was read.
internal static class StaleEntries
{
    public static IReadOnlyList<string> Of(
        ExceptionList exceptions,
        IReadOnlyCollection<EntryMatch> matches,
        Func<CellShape, bool> read)
    {
        var used = matches.ToLookup(match => match.Entry, match => match.Cell);
        return
        [
            .. exceptions.Entries
                .Where(entry => entry.Where.Shapes.Any(read))
                .SelectMany(entry => Unmatched(entry, [.. used[entry.Name]], read)),
        ];
    }

    private static IEnumerable<string> Unmatched(
        AllocationException entry,
        IReadOnlyList<Cell> cells,
        Func<CellShape, bool> read)
    {
        var terminals = entry.Where.Terminals.Except(cells.Select(cell => cell.Terminal));
        var shapes = entry.Where.Shapes.Where(read).Except(cells.Select(cell => cell.Shape));
        return terminals.Select(terminal => "terminal " + terminal)
            .Concat(shapes.Select(shape => "shape " + shape.Text))
            .Select(unmatched => "stale entry '" + entry.Name + "': no site for " + unmatched);
    }
}
