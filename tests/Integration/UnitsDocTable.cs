namespace LinqLite.Integration.Tests;

internal static class UnitsDocTable
{
    public static (string[] Header, IReadOnlyList<string[]> Rows) Read(string path, string firstHeaderCell)
    {
        var lines = File.ReadAllLines(path);
        var start = Array.FindIndex(lines, line => Cells(line)?[0] == firstHeaderCell);
        if (start < 0)
        {
            throw new InvalidDataException("No table with the header cell '" + firstHeaderCell + "' in " + path);
        }

        var rows = lines.Skip(start + 1)
            .TakeWhile(line => line.StartsWith('|'))
            .Select(line => Cells(line)!)
            .Where(row => !row.All(cell => cell.All(c => c is '-' or ' ' or ':')))
            .ToList();
        return (Cells(lines[start])!, rows);
    }

    private static string[]? Cells(string line) => line.StartsWith('|')
        ? line.Trim('|').Split('|').Select(cell => cell.Trim().Trim('`')).ToArray()
        : null;
}
