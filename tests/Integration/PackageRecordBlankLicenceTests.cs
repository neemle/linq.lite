using System.IO.Compression;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PackageRecordBlankLicenceTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("record-blank-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("&#x200B;")]
    public void ABlankLicenceExpressionFailsBeforeARecordIsWritten(string expression)
    {
        var package = Package(expression);

        var (exit, error) = Record(package);

        Assert.Equal(1, exit);
        Assert.Contains("licence expression", error, StringComparison.Ordinal);
        Assert.Equal([package], Directory.EnumerateFiles(directory));
    }

    [Fact]
    public void AnExpressionIsRecordedAsTheNuspecStatesIt()
    {
        var package = Package("MIT OR Apache-2.0");

        var (exit, error) = Record(package);

        Assert.True(exit == 0, error);
        Assert.Contains("\"expression\": \"MIT OR Apache-2.0\"",
            File.ReadAllText(Path.ChangeExtension(package, ".cdx.json")), StringComparison.Ordinal);
        Assert.True(File.Exists(package + ".sha256"));
    }

    private static (int Exit, string Error) Record(string package)
    {
        using var error = new StringWriter();
        return (Commands.Run(["package-record", package], error), error.ToString());
    }

    private string Package(string expression)
    {
        var path = Path.Join(directory, "test.nupkg");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(archive, "test.nuspec", "<package><metadata><id>Test</id><version>1.0.0</version>"
            + "<license type=\"expression\">" + expression + "</license></metadata></package>");
        Write(archive, "lib/Test.Own.dll", "placeholder");
        return path;
    }

    private static void Write(ZipArchive archive, string name, string text)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(text);
    }
}
