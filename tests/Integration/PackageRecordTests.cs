// Runs package-record on the real nupkg: every assembly listed with version, licence and hash, the hash of exactly
// that file beside it, and a failure for an assembly that has no licence source.
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(PackedPackageCollection))]
public sealed class PackageRecordTests(PackedPackage package) : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("linqlite-record-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void TheListNamesEveryAssemblyOfThePackageWithItsVersionLicenceAndHash()
    {
        var nupkg = Copy();

        var (exit, error) = Record(nupkg);

        Assert.True(exit == 0, error);
        using var list = JsonDocument.Parse(File.ReadAllText(Path.ChangeExtension(nupkg, ".cdx.json")));
        var listed = list.RootElement.GetProperty("components").EnumerateArray().Select(Listed).ToList();
        Assert.Equal(Expected(nupkg).Order(), listed.Order());
    }

    [Fact]
    public void TheHashFileHoldsTheSha256OfThePackageFile()
    {
        var nupkg = Copy();

        var (exit, error) = Record(nupkg);

        Assert.True(exit == 0, error);
        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(nupkg)));
        Assert.Equal(hash + "  " + Path.GetFileName(nupkg) + "\n", File.ReadAllText(nupkg + ".sha256"));
    }

    [Fact]
    public void AnAssemblyWithoutALicenceSourceFailsTheCommand()
    {
        var nupkg = Copy();
        using (var archive = ZipFile.Open(nupkg, ZipArchiveMode.Update))
        {
            using var stream = archive.CreateEntry("analyzers/dotnet/cs/Stray.Library.dll").Open();
            stream.WriteByte(0);
        }

        var (exit, error) = Record(nupkg);

        Assert.Equal(1, exit);
        Assert.Contains("analyzers/dotnet/cs/Stray.Library.dll".Safe(), error);
        Assert.False(File.Exists(nupkg + ".sha256"), "a refused package must leave no record");
    }

    [Fact]
    public void AnEntryWithoutALicenceLineDoesNotTakeTheNextOnes()
    {
        var nupkg = Copy();
        using (var archive = ZipFile.Open(nupkg, ZipArchiveMode.Update))
        {
            archive.CreateEntry("analyzers/dotnet/cs/Stray.Library.dll").Open().Dispose();
            using var notice = new StreamWriter(archive.GetEntry("THIRD-PARTY-NOTICES.txt")!.Open());
            notice.BaseStream.Seek(0, SeekOrigin.End);
            notice.Write("\nStray.Library 1.0\nProject: stray\nNext.Library 2.0\nLicence: MIT\n");
        }

        var (exit, error) = Record(nupkg);

        Assert.Equal(1, exit);
        Assert.Contains("analyzers/dotnet/cs/Stray.Library.dll".Safe(), error);
        Assert.False(File.Exists(nupkg + ".sha256"), "a refused package must leave no record");
    }

    private static (int Exit, string Error) Record(string nupkg)
    {
        using var error = new StringWriter();
        return (Commands.Run(["package-record", nupkg], error), error.ToString());
    }

    private static (string, string, string, string) Listed(JsonElement component) => (
        component.GetProperty("name").GetString()!,
        component.GetProperty("version").GetString()!,
        component.GetProperty("licenses")[0].GetProperty("expression").GetString()!,
        component.GetProperty("hashes")[0].GetProperty("content").GetString()!);

    private string Copy()
    {
        var copy = Path.Join(directory, Path.GetFileName(package.FileName));
        File.Copy(package.FileName, copy);
        return copy;
    }

    // Own assemblies carry the version and licence of the package, Composer those of its own nuspec.
    private List<(string, string, string, string)> Expected(string nupkg)
    {
        var composer = XDocument.Load(Directory.EnumerateFiles(package.ComposerDirectory, "*.nuspec").Single());
        using var archive = ZipFile.OpenRead(nupkg);
        return archive.Entries
            .Where(entry => entry.FullName.EndsWith(".dll", StringComparison.Ordinal))
            .Select(entry =>
            {
                var name = Path.GetFileNameWithoutExtension(entry.Name);
                var own = name.StartsWith(package.PackageId + ".", StringComparison.Ordinal);
                using var stream = entry.Open();
                return (
                    name,
                    own ? package.PackageVersion : Field(composer, "version"),
                    own ? Assert.Single(package.Metadata("license")).Value : Field(composer, "license"),
                    Convert.ToHexStringLower(SHA256.HashData(stream)));
            })
            .ToList();
    }

    private static string Field(XDocument spec, string name) =>
        spec.Root!.Descendants().First(element => element.Name.LocalName == name).Value;
}
