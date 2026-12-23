using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsDocDriftTests
{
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
