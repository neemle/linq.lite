using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;

namespace Neemle.LinqLite.Tools;

// The '| Reference class |' table of a document. An Overrides cell holds entries separated by <br>. An entry starts
// with its override name, or names separated by commas, and they end at the first ':' or '('. An entry that starts
// with "no " is a note and "-" stands for none; neither names an override.
internal static class OverrideTable
{
    private const string Header = "| Reference class |";

    // The cells of the header line, then those of each class row; a class has at most one row.
    public static string[][] Rows(string document)
    {
        var table = File.ReadLines(document)
            .SkipWhile(line => !line.StartsWith(Header, StringComparison.Ordinal))
            .TakeWhile(line => line.StartsWith('|'))
            .Select(Cells)
            .ToArray();
        if (table.Length < 3)
        {
            throw new ToolFailure($"no '{Header}' table with rows in {document}");
        }

        RequireOneRowPerClass(table.Skip(2), document);
        return [table[0], .. table[2..]];
    }

    public static string ClassName(string[] cells)
    {
        return cells[0].Trim('`');
    }

    public static IReadOnlySet<(string Class, string Name)> Read(string document)
    {
        var table = Rows(document);
        var column = Array.IndexOf(table[0], "Overrides");
        if (column < 0)
        {
            throw new ToolFailure($"the Reference class table of {document} has no Overrides column");
        }

        return table.Skip(1).SelectMany(cells => Row(cells, column, document)).ToHashSet();
    }

    private static string[] Cells(string line)
    {
        return line.Split('|')[1..].Select(cell => cell.Trim()).ToArray();
    }

    private static void RequireOneRowPerClass(IEnumerable<string[]> rows, string document)
    {
        var repeated = rows.GroupBy(ClassName).FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
        {
            throw new ToolFailure($"the Reference class table of {document} has more than one row for {repeated.Key}");
        }
    }

    private static IEnumerable<(string Class, string Name)> Row(string[] cells, int column, string document)
    {
        var name = ClassName(cells);
        if (cells.Length <= column)
        {
            throw new ToolFailure($"the row of {name} in {document} has no Overrides cell");
        }

        return cells[column]
            .Split("<br>", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(entry => Names(name, entry))
            .Select(found => (name, found));
    }

    private static IEnumerable<string> Names(string row, string entry)
    {
        if (entry == "-" || entry.StartsWith("no ", StringComparison.Ordinal))
        {
            return [];
        }

        var end = entry.IndexOfAny([':', '(']);
        var names = (end < 0 ? entry : entry[..end]).Split(',').Select(name => name.Trim(' ', '`')).ToList();
        return names.All(SyntaxFacts.IsValidIdentifier)
            ? names
            : throw new ToolFailure($"the row of {row} has an entry that does not start with override names: {entry}");
    }
}
