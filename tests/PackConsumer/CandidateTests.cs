using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class CandidateTests(Candidate candidate)
{
    [Fact]
    public void ACandidateWithItsOwnChecksumFileIsTaken()
    {
        var copy = Copy(candidate.Sha256);
        try
        {
            using var taken = new Candidate(copy);

            Assert.Equal(candidate.Sha256, taken.Sha256);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(copy)!, recursive: true);
        }
    }

    [Fact]
    public void AChecksumFileThatDisagreesWithTheCandidateFailsTheRun()
    {
        var other = new string('0', candidate.Sha256.Length);
        var copy = Copy(other);
        try
        {
            var failure = Assert.Throws<InvalidOperationException>(() => new Candidate(copy));

            Assert.Contains(other, failure.Message, StringComparison.Ordinal);
            Assert.Contains(candidate.Sha256, failure.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(copy)!, recursive: true);
        }
    }

    [Fact]
    public void ACandidateOutsideTheRepositoryAndTheTemporaryFolderIsRefused()
    {
        var outside = Path.Join(Path.GetPathRoot(RepoRoot.Find()), "linqlite-elsewhere", "candidate.nupkg");

        var failure = Assert.Throws<InvalidOperationException>(() => new Candidate(outside));

        Assert.Contains(Candidate.Variable, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".nupkg")]
    [InlineData(".nupkg.sha256")]
    public void AFileOfTheCandidateFolderThatLinksOutsideIsRefused(string linked)
    {
        var copy = Copy(candidate.Sha256);
        var directory = Path.GetDirectoryName(copy)!;
        try
        {
            var replaced = Path.ChangeExtension(copy, null) + linked;
            File.Delete(replaced);
            File.CreateSymbolicLink(replaced, Path.Join(Path.GetPathRoot(directory), "etc", "hosts"));

            var failure = Assert.Throws<InvalidOperationException>(() => new Candidate(directory));

            Assert.Contains(Candidate.Variable, failure.Message, StringComparison.Ordinal);
            Assert.Contains(replaced, failure.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private string Copy(string recorded)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-checksum-").FullName;
        var copy = Path.Join(directory, Path.GetFileName(candidate.FileName));
        File.Copy(candidate.FileName, copy);
        File.WriteAllText(copy + ".sha256", recorded + "  " + Path.GetFileName(copy) + "\n");
        return copy;
    }
}
