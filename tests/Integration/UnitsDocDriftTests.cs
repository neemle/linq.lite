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
    public void ReferenceClassRowsMarkedMirroredAreTheReferenceClassesOfTheStates()
    {
        var documented = ReferenceRows()
            .Where(row => row["Disposition"] == "mirrored")
            .ToDictionary(row => row["Reference class"], row => row["Unit"]);
        var coded = UnitTable.States
            .Where(state => state.ReferenceClass is not null)
            .GroupBy(state => state.ReferenceClass!)
            .ToDictionary(group => group.Key, group => string.Join(", ", group.Select(state => state.Name)));

        Assert.Equal(coded, documented);
    }

    [Fact]
    public void ReferenceClassRowsNotMirroredTodayNameNeitherAStateNorAReferenceClassOfAState()
    {
        var states = UnitTable.States.Select(state => state.Name).ToHashSet();
        var classes = UnitTable.States.Select(state => state.ReferenceClass).OfType<string>().ToHashSet();

        foreach (var row in ReferenceRows().Where(row => row["Disposition"] != "mirrored"))
        {
            Assert.DoesNotContain(row["Unit"], states);
            Assert.DoesNotContain(row["Reference class"], classes);
        }
    }

    [Fact]
    public void EveryReferenceClassRowHasADispositionThatMatchesItsUnitAndItsReason()
    {
        var rows = ReferenceRows();

        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            var name = row["Reference class"];
            Assert.True(IsDisposition(row["Disposition"]), name + ": disposition " + row["Disposition"]);
            var notMirrored = row["Disposition"] == "not mirrored";
            Assert.Equal(notMirrored, row["Unit"] == "not mirrored");
            Assert.True(row["Reason"] != string.Empty && (!notMirrored || row["Reason"] != "-"), name + ": reason");
            Assert.NotEqual(string.Empty, row["Overrides"]);
        }

        Assert.Equal(rows.Count, rows.Select(row => row["Reference class"]).Distinct().Count());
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
        var (header, rows) = UnitsDocTable.Read(path, "State");
        var cells = new Dictionary<string, string>();
        foreach (var row in rows)
        {
            for (var i = 1; i < header.Length; i++)
            {
                cells[row[0] + "/" + header[i]] = row[i];
            }
        }

        return cells;
    }

    private static bool IsDisposition(string text)
    {
        const string Step = "mirrored by step ";
        const string StepEnd = " of LINQ-189";
        const string Item = "mirrored by LINQ-";
        if (text.StartsWith(Step, StringComparison.Ordinal) && text.EndsWith(StepEnd, StringComparison.Ordinal))
        {
            return int.TryParse(text[Step.Length..^StepEnd.Length], out _);
        }

        return text is "mirrored" or "not mirrored"
            || (text.StartsWith(Item, StringComparison.Ordinal) && int.TryParse(text[Item.Length..], out _));
    }

    private static List<Dictionary<string, string>> ReferenceRows()
    {
        var (header, rows) = UnitsDocTable.Read(Path.Combine(RepoRoot.Find(), "docs", "units.md"), "Reference class");
        return rows.Select(row => header.Zip(row).ToDictionary(pair => pair.First, pair => pair.Second)).ToList();
    }
}
