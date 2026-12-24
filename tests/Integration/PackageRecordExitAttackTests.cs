using System.IO.Compression;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: LINQ-329, FULL, round 2.
public sealed class PackageRecordExitAttackTests
{
    [Fact]
    public void EmptyLicenceDoesNotProvideALicenceSource()
    {
        var dir = Directory.CreateTempSubdirectory("record-empty-").FullName;
        try
        {
            var package = CreatePackage(dir, "Ghost 1.0\nProject: ghost\nLicence: \n");
            using var error = new StringWriter();

            var exit = Commands.Run(["package-record", package], error);

            Assert.Equal(1, exit);
            Assert.False(File.Exists(Path.ChangeExtension(package, ".cdx.json")));
            Assert.False(File.Exists(package + ".sha256"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static string CreatePackage(string dir, string notice)
    {
        var path = Path.Join(dir, "test.nupkg");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(zip, "test.nuspec", """
            <package><metadata>
              <id>Test</id><version>1.0.0</version>
              <license type="expression">MIT</license>
            </metadata></package>
            """);
        Write(zip, "THIRD-PARTY-NOTICES.txt", notice);
        Write(zip, "analyzers/Ghost.dll", "placeholder");
        return path;
    }

    private static void Write(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(text);
    }
}
