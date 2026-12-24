using System.Diagnostics;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsTableScriptTests : IDisposable
{
    private const string Header =
        "| Reference class | Unit | Disposition | Reason | Overrides |\n| --- | --- | --- | --- | --- |\n";
    private const string Alpha = "| AlphaIterator | Alpha | mirrored | - | GetCount |\n";
    private const string Beta = "| BetaIterator | not mirrored | not mirrored | because | none |\n";

    private readonly string root = Path.Join(Path.GetTempPath(), "units-table-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ATableWithOneRowPerUpstreamClassPasses()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator");
        WriteUpstream("release_10.0", "AlphaIterator", "BetaIterator");

        var (exit, text) = Run(Header + Alpha + Beta);

        Assert.Equal(0, exit);
        Assert.Contains("2 upstream classes in 2 branch folders", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUpstreamClassWithoutARowFailsAndNamesTheClassAndTheBranch()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator", "GammaIterator");
        WriteUpstream("release_10.0", "AlphaIterator", "BetaIterator");

        var (exit, text) = Run(Header + Alpha + Beta);

        Assert.Equal(1, exit);
        Assert.Contains("upstream class GammaIterator (main) has no row", text, StringComparison.Ordinal);
        Assert.DoesNotContain("AlphaIterator", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ARowWithoutAnUpstreamClassFailsAndNamesTheRow()
    {
        WriteUpstream("main", "AlphaIterator");
        WriteUpstream("release_10.0", "AlphaIterator");

        var (exit, text) = Run(Header + Alpha + Beta);

        Assert.Equal(1, exit);
        Assert.Contains("a row for BetaIterator, which no upstream file declares", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ARenamedRowFailsBothWays()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator");
        WriteUpstream("release_10.0", "AlphaIterator", "BetaIterator");

        var renamed = Beta.Replace("BetaIterator", "BetaIterators", StringComparison.Ordinal);
        var (exit, text) = Run(Header + Alpha + renamed);

        Assert.Equal(1, exit);
        Assert.Contains("upstream class BetaIterator (main release_10.0) has no row", text, StringComparison.Ordinal);
        Assert.Contains("a row for BetaIterators, which no upstream file declares", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AClassOfOneBranchOnlyNeedsItsRowAndKeepsItWhenTheOtherBranchLacksIt()
    {
        WriteUpstream("main", "AlphaIterator");
        WriteUpstream("release_10.0", "AlphaIterator", "BetaIterator");

        var (exit, _) = Run(Header + Alpha + Beta);

        Assert.Equal(0, exit);
    }

    [Fact]
    public void ADuplicateRowFails()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator");

        var (exit, text) = Run(Header + Alpha + Alpha + Beta);

        Assert.Equal(1, exit);
        Assert.Contains("more than one row for AlphaIterator", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameInACommentOrAConstraintIsNoClass()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator");
        File.AppendAllText(
            Path.Join(root, "upstream", "main", "Where.cs"),
            "/// class GhostIterator\n// private sealed class GhostIterator\nwhere T : class\n");

        var (exit, _) = Run(Header + Alpha + Beta);

        Assert.Equal(0, exit);
    }

    [Theory]
    [InlineData("Iterator.SpeedOpt.cs")]
    [InlineData("AppendPrepend.cs")]
    [InlineData("AppendPrepend.SpeedOpt.cs")]
    [InlineData("Concat.cs")]
    [InlineData("Concat.SpeedOpt.cs")]
    public void TheScriptReadsTheFilesThatDeclareTheClassesOfTheTable(string file)
    {
        var script = File.ReadAllText(Path.Join(RepoRoot.Find(), "scripts", "check-units-table.sh"));
        var start = script.IndexOf("files=", StringComparison.Ordinal);
        var list = script[start..script.IndexOf("scratch=", start, StringComparison.Ordinal)];

        Assert.Contains(file, list.Split([' ', '"', '\n', '\\']), StringComparer.Ordinal);
    }

    [Fact]
    public void ADocumentWithoutTheTableFailsWithAMessage()
    {
        WriteUpstream("main", "AlphaIterator");

        var (exit, text) = Run("| State | Where |\n| --- | --- |\n| ArrayRoot | ArrayWhere |\n");

        Assert.Equal(2, exit);
        Assert.Contains("no '| Reference class |' table", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AFileOfTheReplacedListIsFetchedAndItsClassNeedsARow()
    {
        WriteClasses(Remote("Where.cs"), "AlphaIterator");
        WriteClasses(Remote("Skip.cs"), "BetaIterator");

        var (missing, text) = Fetch(Header + Alpha);
        var (exit, _) = Fetch(Header + Alpha + Beta);

        Assert.Equal(1, missing);
        Assert.Contains("upstream class BetaIterator (main) has no row", text, StringComparison.Ordinal);
        Assert.Equal(0, exit);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string Remote(string file) => Path.Join(
        root, "remote", "main", "src", "libraries", "System.Linq", "src", "System", "Linq", file);

    private void WriteUpstream(string branch, params string[] classes) =>
        WriteClasses(Path.Join(root, "upstream", branch, "Where.cs"), classes);

    private static void WriteClasses(string file, params string[] classes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var body = string.Concat(classes.Select(name => "        private sealed partial class " + name + "<T>\n"));
        File.WriteAllText(
            file,
            "namespace System.Linq\n{\n    public static partial class Enumerable\n    {\n" + body + "    }\n}\n");
    }

    private (int Exit, string Text) Run(string document) =>
        Run(document, [], ("UPSTREAM_DIR", Path.Join(root, "upstream")));

    private (int Exit, string Text) Fetch(string document) => Run(
        document,
        ["main"],
        ("UPSTREAM_BASE", new Uri(Path.Join(root, "remote")).AbsoluteUri),
        ("UPSTREAM_FILES", "Where.cs Skip.cs"));

    private (int Exit, string Text) Run(
        string document,
        string[] branches,
        params (string Name, string Value)[] settings)
    {
        var doc = Path.Join(root, "units.md");
        File.WriteAllText(doc, document);
        var start = new ProcessStartInfo("bash")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(Path.Join(RepoRoot.Find(), "scripts", "check-units-table.sh"));
        foreach (var branch in branches)
        {
            start.ArgumentList.Add(branch);
        }

        foreach (var (name, value) in settings)
        {
            start.Environment[name] = value;
        }

        start.Environment["UNITS_DOC"] = doc;
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }
}
