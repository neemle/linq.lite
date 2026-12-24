using System.Net;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsOverridesCommandTests : IDisposable
{
    private const string Header =
        "| Reference class | Unit | Disposition | Reason | Overrides |\n| --- | --- | --- | --- | --- |\n";

    private const string Alpha = "| AlphaIterator | Alpha | mirrored | - | Select: composed (state-specific)<br>"
        + "GetCount, ToArray (plain enumeration)<br>no Where override: the base answers |\n";

    private const string Beta = "| `BetaIterator` | not mirrored | not mirrored | because | `Contains` |\n";

    private const string Base = "| Iterator | not mirrored | not mirrored | the base | no override: abstract |\n";

    private const string Parts = "private sealed partial class AlphaIterator<T> : Iterator<T>\n"
        + "{\n"
        + "    private protected override Iterator<T> Clone() => null;\n"
        + "    public override void Dispose() { }\n"
        + "    public override bool MoveNext() => false;\n"
        + "    public override IEnumerable<TResult> Select<TResult>(\n"
        + "        Func<T, TResult> selector) => null;\n"
        + "}\n"
        + "private sealed class BetaIterator<T> : Iterator<T>\n"
        + "{\n"
        + "    public override bool Contains(T value) => false;\n"
        + "}\n"
        + "internal abstract class Iterator<T> { public abstract int GetCount(bool cheap); }\n";

    private const string Speed = "private sealed partial class AlphaIterator<T>\n"
        + "{\n"
        + "    // public override void InAComment() { }\n"
        + "    private const string Text = \"public override void InAString() { }\";\n"
        + "    public override int GetCount(bool cheap) => 0;\n"
        + "    public override T[] ToArray() => null;\n"
        + "}\n";

    private readonly string root = Directory.CreateTempSubdirectory("overrides").FullName;

    [Fact]
    public void PartsOfAClassAreJoinedAndATableThatNamesEveryOverridePasses()
    {
        WriteBranch("main", Speed);

        var (code, output) = Check(Header + Alpha + Beta + Base);

        Assert.Equal(0, code);
        Assert.Equal("units-overrides: ok" + Environment.NewLine, output);
    }

    [Theory]
    [InlineData(", ToArray", "", "AlphaIterator: upstream override ToArray (main) is not in the Overrides cell")]
    [InlineData("Select: composed", "no Select here", "AlphaIterator: upstream override Select (main) is not in")]
    [InlineData(", ToArray", ", ToArray, TryGetLast", "AlphaIterator: the Overrides cell names TryGetLast, an")]
    [InlineData(", ToArray", ", ToArray, MoveNext", "AlphaIterator: the Overrides cell names MoveNext, an")]
    public void ACellThatLacksOrAddsOneNameFailsNamingTheClassAndTheOverride(string old, string changed, string line)
    {
        WriteBranch("main", Speed);

        var (code, output) = Check(Header + Alpha.Replace(old, changed, StringComparison.Ordinal) + Beta + Base);

        Assert.Equal(1, code);
        Assert.StartsWith(line, output, StringComparison.Ordinal);
        Assert.Contains("units-overrides: 1 difference(s) with ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnIndentedRowAndAnEscapedBarAreRead()
    {
        WriteBranch("main", Speed);
        var beta = "  " + Beta.Replace("because", "one \\| two", StringComparison.Ordinal);

        Assert.Equal(0, Check(Header + Alpha + beta + Base).Code);
    }

    [Fact]
    public void TheBranchesAreJoinedAndADifferenceNamesTheBranchesThatHaveTheOverride()
    {
        WriteBranch("main", Speed);
        WriteBranch("release_10.0", Speed + "class BetaIterator<T> { public override int Skip(int n) => n; }\n");

        var (code, output) = Check(Header + Alpha + Beta);
        var listed = Beta.Replace("`Contains`", "Contains<br>Skip (narrower)", StringComparison.Ordinal);

        Assert.Equal(1, code);
        Assert.Contains("BetaIterator: upstream override Skip (release_10.0) is not", output, StringComparison.Ordinal);
        Assert.Equal(0, Check(Header + Alpha + listed).Code);
    }

    [Fact]
    public void ANestedClassKeepsItsOwnOverridesAndNeedsItsOwnRow()
    {
        WriteBranch("main", "class AlphaIterator<T> { class Inner { public override string ToString() => null; } }");

        var (code, output) = Check(Header + Alpha + Beta);

        Assert.Equal(1, code);
        Assert.Contains("Inner: upstream override ToString (main) is not", output, StringComparison.Ordinal);
        Assert.DoesNotContain("AlphaIterator: upstream override ToString", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Header + "| AlphaIterator | a | b | c | Skip and Take are those (x) |\n", "Skip and Take are those")]
    [InlineData(Header + Alpha + Alpha, "more than one row for AlphaIterator")]
    [InlineData(Header + "| AlphaIterator | a |\n", "the row of AlphaIterator")]
    [InlineData(Header + "| AlphaIterator | a | b | c | - | more |\n", "has 6 cells where the header has 5")]
    [InlineData(Header + Alpha + "|\n", "the row of no class")]
    [InlineData("| Reference class | Overrides |\n|\n| AlphaIterator | - |\n", "table with rows")]
    [InlineData("| Reference class | Overrides |\n| AlphaIterator | - |\n| BetaIterator | - |\n", "table with rows")]
    [InlineData("| Reference class | Unit |\n| --- | --- |\n| A | a |\n", "has no Overrides column")]
    [InlineData("| State | Where |\n| --- | --- |\n| ArrayRoot | ArrayWhere |\n", "no '| Reference class |' table")]
    public void ADocumentItCannotReadExitsTwo(string document, string message)
    {
        WriteBranch("main", Speed);

        var (code, output) = Check(document);

        Assert.Equal(2, code);
        Assert.Contains(message, output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "no branch folder in ")]
    [InlineData("", "no upstream file in ")]
    [InlineData("Where.cs|class AlphaIterator { }", "no override method found in the files of main")]
    [InlineData("Where.cs|#if SIZE\nclass A { }\n#endif", "conditional-compilation directive")]
    [InlineData("Where.cs|<html>", "does not parse")]
    public void UpstreamFilesItCannotReadExitTwo(string? file, string message)
    {
        var upstream = Directory.CreateDirectory(Path.Join(root, "upstream")).FullName;
        if (file is not null)
        {
            var branch = Directory.CreateDirectory(Path.Join(upstream, "main")).FullName;
            if (file.Split('|') is [var name, var text])
            {
                File.WriteAllText(Path.Join(branch, name), text);
            }
        }

        var (code, output) = Check(Header + Alpha);

        Assert.Equal(2, code);
        Assert.Contains(message, output, StringComparison.Ordinal);
    }

    [Fact]
    public void ADocumentThatIsNotThereExitsTwo()
    {
        var (code, output) = Run(new Upstream(0), Path.Join(root, "absent.md"), "main");

        Assert.Equal(2, code);
        Assert.Contains("absent.md", output, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenBranchNamesItFetchesTheFilesOfEachAndRetriesAFailedRequestOnce()
    {
        var upstream = new Upstream(1);

        var (code, _) = Run(upstream, WriteDocument(Header + Alpha + Beta), "main", "release/10.0");

        Assert.Equal(0, code);
        Assert.Equal(upstream.Requests[0], upstream.Requests[1]);
        Assert.Contains(
            "https://raw.githubusercontent.com/dotnet/runtime/release/10.0/src/libraries/System.Linq/src/System/Linq/"
                + "Where.SizeOpt.cs",
            upstream.Requests);
    }

    [Fact]
    public void AFileThatCannotBeFetchedExitsTwoAndIsNamed()
    {
        var (code, output) = Run(new Upstream(int.MaxValue), WriteDocument(Header + Alpha), "release/99.0");

        Assert.Equal(2, code);
        Assert.Contains("cannot fetch https://", output, StringComparison.Ordinal);
        Assert.Contains("/release/99.0/", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData]
    [InlineData("units.md")]
    [InlineData("units.md", "--from")]
    [InlineData("units.md", "--other", "folder")]
    [InlineData("", "main")]
    [InlineData("units.md", " ")]
    public void AnUnusableCommandLineExitsTwoWithTheUsage(params string[] args)
    {
        var (code, output) = Run(new Upstream(0), args);

        Assert.Equal(2, code);
        Assert.Contains("usage: units-overrides <document>", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheToolKnowsTheCommandByItsName()
    {
        using var error = new StringWriter();

        // An unknown name: running the command itself would write to the console that other tests capture.
        Assert.Equal(2, Commands.Run(["no-such-command"], error));
        Assert.Contains("units-overrides", error.ToString(), StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output) Run(Upstream upstream, params string[] args)
    {
        using var output = new StringWriter();
        using var http = new HttpClient(upstream);
        var code = UnitsOverridesCommand.Execute(args, http, output, TimeSpan.Zero);
        return (code, output.ToString());
    }

    private void WriteBranch(string branch, string speed)
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "upstream", branch)).FullName;
        File.WriteAllText(Path.Join(folder, "Where.cs"), Parts);
        File.WriteAllText(Path.Join(folder, "Where.SpeedOpt.cs"), speed);
    }

    private string WriteDocument(string document)
    {
        var path = Path.Join(root, "table.md");
        File.WriteAllText(path, document);
        return path;
    }

    private (int Code, string Output) Check(string document)
    {
        return Run(new Upstream(0), WriteDocument(document), "--from", Path.Join(root, "upstream"));
    }

    // Serves the upstream-like files by their name in the address, after the given number of failed answers.
    private sealed class Upstream(int failures) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            Requests.Add(url);
            var text = url.Split('/')[^1] switch
            {
                "Where.cs" => Parts,
                "Where.SpeedOpt.cs" => Speed,
                _ => string.Empty,
            };
            var status = Requests.Count > failures ? HttpStatusCode.OK : HttpStatusCode.NotFound;
            return new HttpResponseMessage(status) { Content = new StringContent(text) };
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }
    }
}
