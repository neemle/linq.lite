using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsDocDriftTests
{
    private const string NoUnit = "no unit";

    [Fact]
    public void UnitsDocAndUnitTableAgreeInBothDirections()
    {
        var documented = ParseDocument(Path.Combine(RepoRoot.Find(), "docs", "units.md"));
        var coded = RenderTable();

        Assert.Empty(coded.Keys.Except(documented.Keys));
        Assert.Empty(documented.Keys.Except(coded.Keys));
        foreach (var (key, value) in coded)
        {
            Assert.Equal(value, documented[key]);
        }
    }

    [Fact]
    public void EveryRefusalReasonIsDocumentedAndEveryDocumentedReasonExists()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), "docs", "units.md"));
        var documented = text[text.IndexOf("## Support check", StringComparison.Ordinal)..].Split('\n')
            .Where(line => line.StartsWith("- `", StringComparison.Ordinal))
            .Select(line => line[3..line.IndexOf('`', 3)])
            .ToList();

        Assert.Equal(Enum.GetNames<RefusalReason>().Order(), documented.Order());
    }

    [Fact]
    public void EmitProjectReferencesNoCompilerPlatformAssembly()
    {
        var references = typeof(ChainPlan).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal));
    }

    private static Dictionary<string, string> RenderTable()
    {
        var cells = new Dictionary<string, string>();
        foreach (var state in UnitTable.States)
        {
            cells[state.Name + "/Reference class"] = state.ReferenceClass ?? "none";
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                cells[state.Name + "/" + op] = state.Next(op)?.Name ?? NoUnit;
            }

            foreach (var terminal in Enum.GetValues<TerminalKind>())
            {
                cells[state.Name + "/" + terminal] = state.Answer(terminal)?.ToString() ?? NoUnit;
            }
        }

        return cells;
    }

    private static Dictionary<string, string> ParseDocument(string path)
    {
        var rows = File.ReadAllLines(path)
            .Where(line => line.StartsWith('|'))
            .Select(line => line.Trim('|').Split('|').Select(cell => cell.Trim().Trim('`')).ToArray())
            .Where(row => !row.All(cell => cell.All(c => c is '-' or ' ' or ':')))
            .ToList();
        var header = rows[0];
        var cells = new Dictionary<string, string>();
        foreach (var row in rows.Skip(1))
        {
            for (var i = 1; i < header.Length; i++)
            {
                cells[row[0] + "/" + header[i]] = row[i];
            }
        }

        return cells;
    }
}
