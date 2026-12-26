using System.Net;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitsClassesCommandTests : IDisposable
{
    private const string Header = "| Reference class | Unit |\n| --- | --- |\n";
    private const string Alpha = "| AlphaIterator | Alpha |\n";
    private const string Beta = "| `BetaIterator` | not mirrored |\n";

    private const string Plain = "public static partial class Enumerable\n{\n"
        + "    private sealed partial class AlphaIterator<T> { }\n"
        + "    // class InALineComment { }\n"
        + "    /*\n    class InABlockComment { }\n    */\n"
        + "    private const string Text = @\"\nclass InAString { }\";\n"
        + "}\n";

    private const string Speed = "public static partial class Enumerable\n{\n"
        + "    private sealed partial class AlphaIterator<T> { }\n"
        + "    private sealed class BetaIterator<T> { }\n"
        + "}\n";

    private readonly string root = Directory.CreateTempSubdirectory("classes").FullName;

    [Fact]
    public void ATableWithOneRowPerClassPassesAndPartsAndCommentsAddNone()
    {
        WriteBranch("main");
        WriteBranch("release_10.0");

        var (code, output) = Check(Header + Alpha + Beta);

        Assert.Equal("units-classes: ok" + Environment.NewLine, output);
        Assert.Equal(0, code);
    }

    [Fact]
    public void AnUpstreamClassWithoutARowFailsAndIsNamedWithItsBranches()
    {
        WriteBranch("main");
        WriteBranch("release_10.0");

        var (code, output) = Check(Header + Alpha);

        Assert.Equal(1, code);
        Assert.StartsWith("upstream class BetaIterator (", output, StringComparison.Ordinal);
        Assert.Contains("main", output, StringComparison.Ordinal);
        Assert.Contains("release_10.0", output, StringComparison.Ordinal);
        Assert.Contains("units-classes: 1 difference(s) with ", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("    const string Text = @\"\n/* \"\" class GhostIterator { }\n\";\n")]
    [InlineData("    const string Text = @\"\n/*\nclass GhostIterator { }\n\";\n")]
    [InlineData("    const string Text = \"\"\"\n        /*\n        class GhostIterator { }\n        \"\"\";\n")]
    [InlineData(
        "    static string Text(int n) => $$\"\"\"\n        /* {{n}}\n        class Ghost { }\n        \"\"\";\n")]
    [InlineData("    #region it doesn't open /* a comment\n    #endregion\n")]
    [InlineData("    const char Quote = '\"'; // \" /*\n")]
    public void ACommentOpenerThatOpensNoCommentHidesNoLaterClassAndAStringDeclaresNone(string before)
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "upstream", "main")).FullName;
        var text = "static class Enumerable\n{\n    class AlphaIterator { }\n" + before
            + "    class LateIterator { }\n}\n";
        File.WriteAllText(Path.Join(folder, "Concat.cs"), text);

        var (code, output) = Check(Header + Alpha);

        Assert.Equal(1, code);
        Assert.StartsWith("upstream class LateIterator (main) has no row", output, StringComparison.Ordinal);
        Assert.Contains("units-classes: 1 difference(s) with ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ARowWithoutAnUpstreamClassFailsAndIsNamed()
    {
        WriteBranch("main");

        var (code, output) = Check(Header + Alpha + Beta + "| GhostIterator | not mirrored |\n");

        Assert.Equal(1, code);
        Assert.Contains("has a row for GhostIterator, which no upstream", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("AppendPrepend.cs")]
    [InlineData("AppendPrepend.SpeedOpt.cs")]
    [InlineData("Concat.cs")]
    [InlineData("Concat.SpeedOpt.cs")]
    public void GivenBranchNamesItReadsTheAppendPrependAndConcatFilesOfEach(string file)
    {
        var (code, output) = Run(new Upstream(file), WriteDocument(Header + Alpha), "main", "release/10.0");

        Assert.Equal(1, code);
        Assert.StartsWith(
            "upstream class GammaIterator (main release/10.0) has no row", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AFileThatCannotBeFetchedExitsTwoAndIsNamed()
    {
        var upstream = new Upstream("Concat.cs", HttpStatusCode.NotFound);

        var (code, output) = Run(upstream, WriteDocument(Header + Alpha), "main");

        Assert.Equal(2, code);
        Assert.Contains("units-classes: cannot fetch https://", output, StringComparison.Ordinal);
        Assert.Contains("/Concat.cs", output, StringComparison.Ordinal);
    }

    [Fact]
    public void FilesWithoutAClassExitTwo()
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "upstream", "main")).FullName;
        File.WriteAllText(Path.Join(folder, "Concat.cs"), "// nothing\n");

        var (code, output) = Check(Header + Alpha);

        Assert.Equal(2, code);
        Assert.Contains("no class declaration found in the files of main", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheToolKnowsTheCommandAndItsUsage()
    {
        using var error = new StringWriter();

        // An unknown name: running the command itself would write to the console that other tests capture.
        Assert.Equal(2, Commands.Run(["no-such-command"], error));
        Assert.Contains("units-classes", error.ToString(), StringComparison.Ordinal);
        Assert.Contains("usage: units-classes <document>", Run(new Upstream("-"), "a.md").Output);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output) Run(Upstream upstream, params string[] args)
    {
        using var output = new StringWriter();
        using var http = new HttpClient(upstream);
        var code = UnitsClassesCommand.Execute(args, http, output, TimeSpan.Zero);
        return (code, output.ToString());
    }

    private void WriteBranch(string branch)
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "upstream", branch)).FullName;
        File.WriteAllText(Path.Join(folder, "AppendPrepend.cs"), Plain);
        File.WriteAllText(Path.Join(folder, "AppendPrepend.SpeedOpt.cs"), Speed);
    }

    private string WriteDocument(string document)
    {
        var path = Path.Join(root, "table.md");
        File.WriteAllText(path, document);
        return path;
    }

    private (int Code, string Output) Check(string document)
    {
        return Run(new Upstream("-"), WriteDocument(document), "--from", Path.Join(root, "upstream"));
    }

    private sealed class Upstream(string named, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var match = request.RequestUri!.Segments[^1] == named;
            var text = match ? "class GammaIterator { }" : "class AlphaIterator { }";
            return new HttpResponseMessage(match ? status : HttpStatusCode.OK) { Content = new StringContent(text) };
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }
    }
}
