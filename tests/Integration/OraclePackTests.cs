using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OraclePackTests : IDisposable
{
    private readonly OraclePackWork work = new();

    [Fact]
    public void AJitPackListsEveryFileOnceWithItsOwnBytesAndDigest()
    {
        work.Prepared("on");

        var manifest = work.Pack("oracle-jit", "on");

        string[] expected =
        [
            "alloc-gate.json", "gen-index.json", "gen.txt", "gen.zip", "output-off.txt", "output.txt", "report.sarif",
        ];
        var names = manifest.Files.Select(f => f.Path).Order(StringComparer.Ordinal);
        Assert.True(names.SequenceEqual(expected), "the file names");
        foreach (var file in manifest.Files)
        {
            var bytes = File.ReadAllBytes(Path.Join(work.Out(), file.Path));
            Assert.True(file.Bytes == bytes.Length, "the bytes of " + file.Path);
            Assert.True(file.Sha256 == Convert.ToHexStringLower(SHA256.HashData(bytes)), "the digest of " + file.Path);
        }
    }

    [Fact]
    public void ThePackedCopiesAreTheFilesOfTheWorkFolder()
    {
        work.Prepared("on");

        work.Pack("oracle-jit", "on");

        Assert.True(Copied(Path.Join("on", "output.txt"), "output.txt"), "output.txt is copied byte for byte");
        Assert.True(Copied(Path.Join("off", "output.txt"), "output-off.txt"), "the off output is copied too");
        Assert.True(Copied("gen.txt", "gen.txt"), "gen.txt is copied byte for byte");
    }

    [Fact]
    public void TheManifestOnDiskIsTheOneReturnedAndCarriesIdentityAndFacts()
    {
        work.Prepared("on");

        var manifest = work.Pack("oracle-jit", "on");

        var read = ManifestFiles.ReadAll<ArtifactManifest>(work.Out(), "manifest.json")[0];
        Assert.True(read.Identity == new ArtifactIdentity("oracle-jit", "10.0.x", "on", "3333"), "the identity");
        Assert.True(read.Files.SequenceEqual(manifest.Files), "the files of the manifest on disk");
        Assert.True(read.Facts["counts"] == OraclePackWork.Counts, "the counts fact");
        var program = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(OraclePackWork.Program)));
        Assert.True(read.Facts["program_sha256"] == program, "the program fact");
        Assert.False(read.Facts.ContainsKey("il_warnings"));
    }

    [Fact]
    public void TheZipHoldsEveryGeneratedFileInOrdinalPathOrderWithItsContent()
    {
        work.Prepared("on");
        work.Pack("oracle-jit", "on");

        using var zip = ZipFile.OpenRead(Path.Join(work.Out(), "gen.zip"));

        string[] expected = ["Z.g.cs", "a.g.cs", "dir/x.g.cs"];
        Assert.True(zip.Entries.Select(e => e.FullName).SequenceEqual(expected), "the entry names in ordinal order");
        foreach (var entry in zip.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            Assert.True(reader.ReadToEnd() == OraclePackWork.Tree[entry.FullName], "the content of " + entry.FullName);
        }
    }

    [Fact]
    public void TheIndexHoldsPathBytesAndDigestOfEveryGeneratedFile()
    {
        work.Prepared("on");
        work.Pack("oracle-jit", "on");

        var index = ManifestFiles.ReadAll<ArtifactFile[]>(work.Out(), "gen-index.json")[0];

        string[] expected = ["Z.g.cs", "a.g.cs", "dir/x.g.cs"];
        Assert.True(index.Select(f => f.Path).SequenceEqual(expected), "the paths in ordinal order");
        foreach (var file in index)
        {
            var bytes = Encoding.UTF8.GetBytes(OraclePackWork.Tree[file.Path]);
            Assert.True(file.Bytes == bytes.Length, "the bytes of " + file.Path);
            Assert.True(file.Sha256 == Convert.ToHexStringLower(SHA256.HashData(bytes)), "the digest of " + file.Path);
        }
    }

    [Fact]
    public void TwoPacksOfTheSameInputWriteTheSameZip()
    {
        work.Prepared("on");
        work.Pack("oracle-jit", "on");
        work.Pack("oracle-jit", "on", work.Out("second"));

        var first = File.ReadAllBytes(Path.Join(work.Out(), "gen.zip"));
        var second = File.ReadAllBytes(Path.Join(work.Out("second"), "gen.zip"));

        Assert.True(first.SequenceEqual(second), "the zip bytes");
    }

    [Fact]
    public void ALegWithoutAGeneratedTreeIsPackedWithoutZipAndIndex()
    {
        work.Prepared("off", withTree: false);

        var manifest = work.Pack("oracle-aot", "off");

        Assert.DoesNotContain(manifest.Files, f => f.Path is "gen.zip" or "gen-index.json");
        Assert.True(manifest.Files.Any(f => f.Path == "aot.log"), "aot.log is listed");
    }

    [Fact]
    public void ALegRecordsTheInfoLineOfItsModeAndItsIlWarnings()
    {
        work.Prepared("on");

        var manifest = work.Pack("oracle-aot", "on");

        Assert.True(manifest.Facts["info"] == work.InfoLine("on"), "the info fact");
        Assert.True(manifest.Facts["il_warnings"] == "0", "the il_warnings fact");
        Assert.True(manifest.Files.Any(f => f.Path == "gen.zip"), "the tree of the on build is packed");
    }

    [Fact]
    public void ALogWithTheInfoLinesOfBothModesGivesEachLegTheLineOfItsOwnMode()
    {
        work.Prepared("on");
        var onLine = work.InfoLine("on").Replace("warnings=0", "warnings=4");
        File.WriteAllText(Path.Join(work.Work, "aot.log"), work.InfoLine("off") + "\n" + onLine + "\n");

        var manifest = work.Pack("oracle-aot", "on");

        Assert.True(manifest.Facts["il_warnings"] == "4", "the il_warnings fact of the on line");
    }

    public void Dispose()
    {
        work.Dispose();
    }

    private bool Copied(string fromWork, string fromOut)
    {
        var source = File.ReadAllBytes(Path.Join(work.Work, fromWork));
        return source.SequenceEqual(File.ReadAllBytes(Path.Join(work.Out(), fromOut)));
    }
}
