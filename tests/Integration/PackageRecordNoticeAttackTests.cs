using System.IO.Compression;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: LINQ-329, FULL, round 1.
public sealed class PackageRecordNoticeAttackTests
{
    [Fact]
    public void AComponentCannotBorrowTheNextComponentsLicence()
    {
        var dir = Directory.CreateTempSubdirectory("record-notice-").FullName;
        try
        {
            var package = Path.Join(dir, "test.nupkg");
            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                Write(zip, "test.nuspec", """
                    <package><metadata>
                      <id>Test</id><version>1.0.0</version>
                      <license type="expression">MIT</license>
                    </metadata></package>
                    """);
                Write(zip, "THIRD-PARTY-NOTICES.txt", """
                    Ghost 1.0
                    Project: ghost
                    Other 2.0
                    Licence: Apache-2.0
                    """);
                Write(zip, "analyzers/Ghost.dll", "placeholder");
            }

            using var error = new StringWriter();
            var exit = Commands.Run(["package-record", package], error);

            Assert.Equal(1, exit);
            Assert.Contains("Ghost.dll".Safe(), error.ToString());
            Assert.False(File.Exists(package + ".sha256"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void Write(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(text);
    }
}
