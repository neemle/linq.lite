using System.Globalization;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

// The gate against a consumer build that the generator breaks: the output for a broad set of chains compiles at each
// language version, unoptimised and optimised, with arithmetic checked and every warning, nullable too, an error.
public sealed class CompileMatrixTests
{
    // The programs of a cell are compiled one after another, so memory holds one of them.
    private const int Chunk = 200;

    private const int Shown = 30;

    // Before C# 11 only chains over arrays and lists have a form, so far fewer of the chains are intercepted.
    private const int OlderFloor = 1200;

    public static TheoryData<LanguageVersion, OptimizationLevel> Cells
    {
        get
        {
            var cells = new TheoryData<LanguageVersion, OptimizationLevel>();
            foreach (var version in new[]
            {
                LanguageVersion.CSharp7_3, LanguageVersion.CSharp8, LanguageVersion.CSharp10,
                LanguageVersion.CSharp11, LanguageVersion.CSharp12, LanguageVersion.CSharp13, LanguageVersion.Latest,
            })
            {
                cells.Add(version, OptimizationLevel.Debug);
                cells.Add(version, OptimizationLevel.Release);
            }

            return cells;
        }
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void TheGeneratedCodeOfEveryChainCompiles(LanguageVersion version, OptimizationLevel level)
    {
        // The report names what was left out, so the two ends of the versions also prove that the check of the
        // model's names refuses none of these chains and that most of them are intercepted at all.
        var report = version is LanguageVersion.CSharp7_3 or LanguageVersion.Latest;
        var broken = new Dictionary<string, (int Count, string Line)>(StringComparer.Ordinal);
        var documents = 0;
        var entries = new List<Diagnostic>();
        foreach (var program in CompileMatrixCorpus.Programs(version, Chunk))
        {
            var cell = Harness.Cell(program, version, level, report);
            documents += cell.Documents;
            entries.AddRange(cell.Report.Where(entry => entry.Id != ReportDescriptors.SummaryId));
            foreach (var error in cell.Broken)
            {
                var key = error.Id + " " + error.GetMessage(CultureInfo.InvariantCulture);
                var seen = broken.GetValueOrDefault(key);
                broken[key] = (seen.Count + 1, seen.Line ?? Line(error));
            }
        }

        Assert.True(broken.Count == 0, broken.Count + " kinds of break:" + Environment.NewLine + string.Join(
            Environment.NewLine,
            broken.Take(Shown).Select(one => one.Value.Count + " x " + one.Key + " | " + one.Value.Line)));
        Assert.True(documents > 1000, "only " + documents + " documents");
        if (report)
        {
            AssertRead(entries, version == LanguageVersion.Latest ? entries.Count / 2 : OlderFloor);
        }
    }

    private static void AssertRead(List<Diagnostic> entries, int floor)
    {
        var unsound = entries
            .Where(entry => Reason(entry) == nameof(RefusalReason.GeneratedCodeNotSound))
            .Select(entry => entry.Properties[ReportDescriptors.ChainProperty] + " " + Line(entry))
            .Take(Shown)
            .ToList();
        var intercepted = entries.Count(entry => entry.Id == ReportDescriptors.InterceptedId);

        Assert.True(unsound.Count == 0, string.Join(Environment.NewLine, unsound));
        Assert.True(intercepted > floor, intercepted + " of " + entries.Count + " intercepted");
    }

    private static string? Reason(Diagnostic entry) =>
        entry.Properties.GetValueOrDefault(ReportDescriptors.ReasonProperty);

    private static string Line(Diagnostic error)
    {
        if (error.Location.SourceTree is not { } tree)
        {
            return string.Empty;
        }

        var line = error.Location.GetLineSpan().StartLinePosition.Line;
        return Path.GetFileName(tree.FilePath) + ": " + tree.GetText().Lines[line].ToString().Trim();
    }
}
