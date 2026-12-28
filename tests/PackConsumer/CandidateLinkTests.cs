// Provenance: LINQ-330, FULL, round 2.
using System.IO.Compression;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

[Collection("Candidate temp environment")]
public sealed class CandidateLinkTests
{
    [Fact]
    public void LinkInsideTemporaryRootCannotReadOutsideAllowedRoots()
    {
        var originalTemp = Environment.GetEnvironmentVariable("TMPDIR");
        var work = Directory.CreateTempSubdirectory("candidate-link-test-").FullName;

        try
        {
            var allowed = Directory.CreateDirectory(Path.Join(work, "allowed")).FullName;
            var outside = Directory.CreateDirectory(Path.Join(work, "outside")).FullName;
            var package = Path.Join(outside, "candidate.nupkg");

            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("candidate.nuspec").Open()))
            {
                writer.Write("<package><metadata><id>Candidate</id>" +
                             "<version>1.0.0</version></metadata></package>");
            }

            // The outside directory must also be outside the repository.
            var relative = Path.GetRelativePath(RepoRoot.Find(), outside);
            Assert.True(Path.IsPathRooted(relative) ||
                        relative.Split(Path.DirectorySeparatorChar)[0] == "..");

            Environment.SetEnvironmentVariable("TMPDIR", allowed);
            Assert.Equal(
                Path.TrimEndingDirectorySeparator(allowed),
                Path.TrimEndingDirectorySeparator(Path.GetTempPath()));

            var link = Path.Join(allowed, "link");
            Directory.CreateSymbolicLink(link, outside);

            var error = Assert.Throws<InvalidOperationException>(() =>
            {
                using var candidate = new Candidate(Path.Join(link, "candidate.nupkg"));
            });
            Assert.Contains(Candidate.Variable, error.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TMPDIR", originalTemp);
            Directory.Delete(work, recursive: true);
        }
    }
}
