using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PreCommitCommandTests
{
    [Theory]
    [InlineData(1, 0, 0, "git,git,dotnet")]
    [InlineData(1, 2, 2, "git,git,dotnet")]
    [InlineData(0, 0, 1, "git")]
    public void StyleRunsOnlyAfterACleanLint(int search, int format, int exit, string calls)
    {
        var asked = new List<string>();
        var command = new PreCommitCommand(
            call =>
            {
                asked.Add(call.File);
                return new ProcessResult(call.File == "git" ? search : format, "", "");
            },
            TextWriter.Null,
            TextWriter.Null);

        var code = command.Execute(RepoRoot.Find());

        Assert.Equal((exit, calls), (code, string.Join(',', asked)));
    }

    [Fact]
    public void TheHookOfTheRepositoryCallsThisCommandWithoutAShell()
    {
        var head = File.ReadLines(Path.Join(RepoRoot.Find(), ".githooks", "pre-commit")).First();

        Assert.Equal(
            "#!/usr/bin/env -S dotnet run --project tools/Neemle.LinqLite.Tools -c Release -- pre-commit", head);
    }
}
