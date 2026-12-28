using System.Net;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsTableCommandTests : IDisposable
{
    private const string Header =
        "| Reference class | Unit | Disposition | Reason | Overrides |\n| --- | --- | --- | --- | --- |\n";
    private const string Alpha = "| AlphaIterator | Alpha | mirrored | - | GetCount |\n";
    private const string Beta = "| BetaIterator | not mirrored | not mirrored | because | none |\n";

    private readonly string root = Directory.CreateTempSubdirectory("units-table").FullName;

    private string? files;

    [Fact]
    public void ATableWithOneRowPerUpstreamClassPasses()
    {
        WriteUpstream("main", "AlphaIterator", "BetaIterator");
        WriteUpstream("release_10.0", "AlphaIterator", "BetaIterator");

        var (exit, text) = Run(Header + Alpha + Beta);

        Assert.Equal(0, exit);
        Assert.Equal(
            "units table: 2 upstream classes in 2 branch folders, each with one row, no row without a class"
            + Environment.NewLine,
            text);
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
        Assert.Contains("units table check failed", text, StringComparison.Ordinal);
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

    [Fact]
    public void ADocumentWithoutTheTableFailsWithAMessage()
    {
        WriteUpstream("main", "AlphaIterator");

        var (exit, text) = Run("| State | Where |\n| --- | --- |\n| ArrayRoot | ArrayWhere |\n");

        Assert.Equal(2, exit);
        Assert.Contains("no '| Reference class |' table", text, StringComparison.Ordinal);
    }

    [Fact]
    public void FilesWithoutAClassExitTwo()
    {
        WriteUpstream("main");

        var (exit, text) = Run(Header + Alpha);

        Assert.Equal(2, exit);
        Assert.Contains("no class declaration found", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBranchesAreFetchedFromTheUpstreamAndChecked()
    {
        var stub = new StubHttp((url, _) => (HttpStatusCode.OK,
            url.EndsWith("/Where.cs", StringComparison.Ordinal) ? "class AlphaIterator\n" : ""));

        var (exit, text) = Fetch(stub, Header + Alpha, "main", "release/10.0");

        Assert.Equal(0, exit);
        Assert.Contains("1 upstream classes in 2 branch folders", text, StringComparison.Ordinal);
        Assert.Equal(24, stub.Asked.Count);
        Assert.Equal(
            "https://upstream.test/release/10.0/src/libraries/System.Linq/src/System/Linq/Concat.SpeedOpt.cs",
            stub.Asked[^1]);
    }

    [Fact]
    public void AFileOfTheReplacedListIsFetchedAndItsClassNeedsARow()
    {
        var stub = new StubHttp((url, _) => (HttpStatusCode.OK,
            url.EndsWith("/Skip.cs", StringComparison.Ordinal) ? "class BetaIterator\n" : "class AlphaIterator\n"));
        files = "Where.cs Skip.cs";

        var (missing, text) = Fetch(stub, Header + Alpha, "main");
        var (exit, _) = Fetch(stub, Header + Alpha + Beta, "main");

        Assert.Equal(1, missing);
        Assert.Contains("upstream class BetaIterator (main) has no row", text, StringComparison.Ordinal);
        Assert.Equal(0, exit);
        Assert.Equal(4, stub.Asked.Count);
    }

    [Fact]
    public void AFileThatCannotBeFetchedIsTriedTwiceAndExitsTwo()
    {
        var stub = new StubHttp((_, _) => (HttpStatusCode.NotFound, ""));

        var (exit, text) = Fetch(stub, Header + Alpha, "main");

        Assert.Equal(2, exit);
        Assert.Equal(2, stub.Asked.Count);
        Assert.Contains("cannot fetch https://upstream.test/main/", text, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutABranchAndAFolderTheUsageIsPrinted()
    {
        var (exit, text) = Fetch(new StubHttp((_, _) => (HttpStatusCode.OK, "")), Header + Alpha);

        Assert.Equal(2, exit);
        Assert.Contains("usage: check-units-table", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../Escaped.cs", "main")]
    [InlineData("sub/Where.cs", "main")]
    [InlineData("..\\Where.cs", "main")]
    [InlineData("C:Where.cs", "main")]
    [InlineData("..", "main")]
    [InlineData("Where.cs", "..")]
    [InlineData("Where.cs", ".")]
    [InlineData("Where.cs", "main/")]
    [InlineData("Where.cs", "main?x")]
    [InlineData("Where.cs", "%2e%2e")]
    [InlineData("Where#.cs", "main")]
    public void ANameThatIsNotAPlainOneIsRefusedBeforeAnyFetch(string file, string branch)
    {
        var stub = new StubHttp((_, _) => (HttpStatusCode.OK, "class AlphaIterator\n"));
        files = "Where.cs " + file;

        var (exit, text) = Fetch(stub, Header + Alpha, branch);

        Assert.Equal(2, exit);
        Assert.Empty(stub.Asked);
        Assert.Contains("not a plain name, nothing is fetched: ", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("release/10.0", "release_10.0")]
    [InlineData("main", "Main")]
    public void TwoBranchesThatWouldShareAFolderAreRefused(string one, string other)
    {
        var stub = new StubHttp((_, _) => (HttpStatusCode.OK, "class AlphaIterator\n"));

        var (exit, text) = Fetch(stub, Header + Alpha, one, other);

        Assert.Equal(2, exit);
        Assert.Empty(stub.Asked);
        Assert.Contains("nothing is fetched: " + other, text, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private void WriteUpstream(string branch, params string[] classes)
    {
        var folder = Path.Join(root, "upstream", branch);
        Directory.CreateDirectory(folder);
        var body = string.Concat(classes.Select(name => "        private sealed partial class " + name + "<T>\n"));
        File.WriteAllText(
            Path.Join(folder, "Where.cs"),
            "namespace System.Linq\n{\n    public static partial class Enumerable\n    {\n" + body + "    }\n}\n");
    }

    private (int Exit, string Text) Run(string document)
    {
        return Execute(document, Path.Join(root, "upstream"), null, []);
    }

    private (int Exit, string Text) Fetch(StubHttp stub, string document, params string[] branches)
    {
        return Execute(document, null, stub, branches);
    }

    private (int Exit, string Text) Execute(string document, string? folder, StubHttp? stub, string[] branches)
    {
        var doc = Path.Join(root, "units.md");
        File.WriteAllText(doc, document);
        using var text = new StringWriter();
        var variables = new Dictionary<string, string?>
        {
            ["UNITS_DOC"] = doc,
            ["UPSTREAM_DIR"] = folder,
            ["UPSTREAM_BASE"] = "https://upstream.test",
            ["UPSTREAM_FILES"] = files,
        };
        var context = new ToolContext(text, name => variables.GetValueOrDefault(name));
        Func<HttpClient>? client = stub is null ? null : () => new HttpClient(stub);
        var code = new UnitsTableCommand(client, context, text, TimeSpan.Zero).Run(branches);
        return (code, text.ToString());
    }
}
