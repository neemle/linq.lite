using System.Text.Json;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

// The file of a leg in which every exception of the list is in use, for tests of the gates around it.
internal static class AllocationLegFixture
{
    public static string Text => JsonSerializer.Serialize(
        new AllocationLeg(1, [.. AllocationExceptions.All.Entries.SelectMany(Used)]));

    private static IEnumerable<EntryMatch> Used(AllocationException entry) =>
        from terminal in entry.Where.Terminals
        from shape in entry.Where.Shapes
        where shape.Closed
        select new EntryMatch(entry.Name, new Cell(terminal, shape));
}
