using System.IO.Compression;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CodeScanSourcesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("code-scan-sources-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void EverySourceHeldByTheArchiveIsAcceptedAndCounted()
    {
        var first = Source("emitted/g/First.g.cs");
        var second = Source("emitted/Second.g.cs");
        Source("emitted/notes.txt");
        Archive(first, second, Source("other/Third.cs"));
        using var output = new StringWriter();

        var code = new CodeScanSourcesCommand(new ToolContext(output, _ => null)).Run(Arguments());

        Assert.Equal(0, code);
        GateAssert.Names(output.ToString(), "all 2 .cs files");
    }

    [Fact]
    public void ASourceTheArchiveDoesNotHoldFailsAndIsNamed()
    {
        var held = Source("emitted/Held.g.cs");
        Source("emitted/g/Left.g.cs");
        Archive(held);

        var failure = Refusal();

        GateAssert.Names(failure, "1 of 2 .cs files are not in the database source archive");
        GateAssert.Names(failure, "Left.g.cs");
    }

    [Fact]
    public void ASourceHeldUnderAnotherFolderDoesNotCount()
    {
        Source("emitted/Same.g.cs");
        Archive(Source("other/Same.g.cs"));

        GateAssert.Names(Refusal(), "1 of 1 .cs files are not in the database source archive");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFolderWithoutAnySourceFailsInsteadOfPassingOnNothing(bool exists)
    {
        if (exists)
        {
            Source("emitted/notes.txt");
        }

        Archive();

        GateAssert.Names(Refusal(), "no .cs file under");
    }

    [Fact]
    public void ADatabaseWithoutASourceArchiveFails()
    {
        Source("emitted/First.g.cs");

        GateAssert.Names(Refusal(), "the source archive of the database is missing");
    }

    [Fact]
    public void TheCommandIsRegisteredAndRefusesAnArgumentListOfTheWrongSize()
    {
        using var error = new StringWriter();

        var code = Commands.Run(["code-scan-sources", "database"], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "usage: code-scan-sources <database dir> <sources dir>");
    }

    private string Source(string relative)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "class C;");
        return path;
    }

    private void Archive(params string[] files)
    {
        var database = Directory.CreateDirectory(Path.Combine(_root, "database")).FullName;
        using var zip = ZipFile.Open(Path.Combine(database, "src.zip"), ZipArchiveMode.Create);
        foreach (var file in files)
        {
            zip.CreateEntry(Path.GetFullPath(file).Replace('\\', '/').TrimStart('/'));
        }
    }

    private string[] Arguments() => [Path.Combine(_root, "database"), Path.Combine(_root, "emitted")];

    private string Refusal() =>
        Assert.Throws<ToolFailure>(() => new CodeScanSourcesCommand().Run(Arguments())).Message;
}
