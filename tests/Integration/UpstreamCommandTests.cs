using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UpstreamCommandTests : IDisposable
{
    private readonly UpstreamWorkspace workspace = new();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void AnythingButABranchAndAWorkDirectoryIsAUsageError(int count)
    {
        var code = workspace.Run([.. Enumerable.Repeat("main", count)]);

        Refused(code, "usage: upstream-linq");
    }

    [Theory]
    [InlineData("release/9.0")]
    [InlineData("release/10.1")]
    [InlineData("release/010.0")]
    [InlineData("release/10.0\n")]
    [InlineData("--upload-pack=x")]
    [InlineData("Main")]
    [InlineData("")]
    public void AnUnknownBranchIsRefused(string branch)
    {
        Refused(workspace.Run(branch), "unknown branch");
    }

    [Fact]
    public void ARelativeWorkDirectoryIsRefused()
    {
        Refused(workspace.Run(["main", "work"]), "absolute");
    }

    [Fact]
    public void AWorkDirectoryThatHoldsAnythingIsRefusedAndKept()
    {
        Directory.CreateDirectory(workspace.Work);
        var kept = Path.Join(workspace.Work, "kept.txt");
        File.WriteAllText(kept, "kept");

        var code = workspace.Run("main");

        Assert.Equal(2, code);
        Assert.Contains("not an empty directory", workspace.Output);
        Assert.Equal([kept], Directory.EnumerateFileSystemEntries(workspace.Work));
        Assert.Empty(workspace.Steps);
    }

    [Theory]
    [InlineData("artifacts")]
    [InlineData("new")]
    [InlineData("new/../other/deep")]
    public void AWorkDirectoryInsideTheRepositoryIsRefused(string inside)
    {
        Refused(workspace.Run(["main", Path.Join(workspace.Root, inside)]), "inside the repository");
        Assert.Equal(4, Directory.EnumerateFileSystemEntries(workspace.Root).Count());
    }

    [Fact]
    public void AWorkDirectoryReachedThroughALinkIntoTheRepositoryIsRefused()
    {
        var link = Path.Join(Path.GetDirectoryName(workspace.Work), "link");
        Directory.CreateSymbolicLink(link, workspace.Root);

        var code = workspace.Run(["main", Path.Join(link, "work")]);

        Refused(code, "inside the repository");
    }

    [Fact]
    public void AFolderBesideTheRepositoryWhoseNameStartsWithTheNameOfItIsAccepted()
    {
        Assert.Null(UpstreamWorkDir.Problem(workspace.Root + "-work", workspace.Root));
    }

    [Fact]
    public void BothTreesAreFetchedShallowAndSparseAndTheirHeadsArePrinted()
    {
        workspace.Run("release/10.0");

        var git = workspace.Steps.Where(step => step.File == "git" && step.Directory == workspace.Work).ToList();
        Assert.Equal(6, git.Count);
        string[] clone =
        [
            "clone", "--depth", "1", "--filter=blob:none", "--sparse", "--branch", "release/10.0",
            "https://github.com/dotnet/runtime", "runtime",
        ];
        Assert.Equal(clone, git[0].Arguments);
        Assert.Contains("src/libraries/System.Linq/tests", git[1].Arguments);
        Assert.Contains("src/Microsoft.DotNet.XUnitExtensions.Shared", git[4].Arguments);
        Assert.Contains(UpstreamWorkspace.RuntimeSha, workspace.Output);
        Assert.Contains(UpstreamWorkspace.ArcadeSha, workspace.Output);
        Assert.Contains("glue: skipped $(CoreLibSharedDir)System\\Shared.cs", workspace.Output);
    }

    [Fact]
    public void AFetchThatFailsOnceIsRepeated()
    {
        workspace.Answer = step => step.Arguments[0] == "clone" && !Repeated(step)
            ? new ProcessResult(128, "", "no route")
            : null;

        workspace.Run("main");

        Assert.Equal(4, workspace.Steps.Count(step => step.Arguments[0] == "clone"));
        Assert.True(File.Exists(Path.Join(workspace.Glue, "System.Linq.Tests.csproj")));
    }

    [Fact]
    public void AKilledCloneLeavesNoFolderInTheWayOfItsRepetition()
    {
        var folder = Path.Join(workspace.Work, "runtime");
        var left = Path.Join(folder, "partial");
        workspace.Answer = step =>
        {
            if (step.Arguments[0] != "clone" || step.Arguments[^1] != "runtime")
            {
                return null;
            }

            if (Repeated(step))
            {
                return Directory.Exists(folder) ? new ProcessResult(128, "", "already exists") : null;
            }

            Directory.CreateDirectory(folder);
            File.WriteAllText(left, "");
            return new ProcessResult(ProcessRunner.LimitExitCode, "", "killed");
        };

        workspace.Run("main");

        Assert.False(File.Exists(left));
        Assert.True(File.Exists(Path.Join(workspace.Glue, "System.Linq.Tests.csproj")));
    }

    [Fact]
    public void AFetchThatFailsTwiceIsAFailureOfTheTool()
    {
        workspace.Answer = step => step.Arguments[0] == "clone" ? new ProcessResult(128, "", "no route") : null;

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("main"));

        Assert.Contains("no route", failure.Message);
        Assert.Equal(2, workspace.Steps.Count(step => step.Arguments[0] == "clone"));
    }

    [Fact]
    public void AGivenFolderReplacesTheFetch()
    {
        UpstreamWorkspace.WriteTree(workspace.Given);
        workspace.Variables["UPSTREAM_DIR"] = workspace.Given;

        workspace.Run("release/10.0");

        Assert.DoesNotContain(workspace.Steps, step => step.Arguments.Contains("clone"));
        var project = File.ReadAllText(Path.Join(workspace.Glue, "System.Linq.Tests.csproj"));
        Assert.Contains(Path.Join(workspace.Given, "runtime"), project);
    }

    [Fact]
    public void AGivenFolderWithoutBothTreesIsAFailureOfTheTool()
    {
        Directory.CreateDirectory(Path.Join(workspace.Given, "runtime"));
        workspace.Variables["UPSTREAM_DIR"] = workspace.Given;

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("release/10.0"));

        Assert.Contains("arcade", failure.Message);
    }

    [Fact]
    public void AnUpstreamTreeWithoutTheTestProjectIsAFailureOfTheTool()
    {
        workspace.Answer = _ => new ProcessResult(0, "", "");

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("release/10.0"));

        Assert.Contains("System.Linq.Tests.csproj", failure.Message);
    }

    public void Dispose()
    {
        workspace.Dispose();
    }

    private bool Repeated(UpstreamStep step) => workspace.Steps.Count(earlier => ReferenceEquals(earlier, step)) > 1;

    private void Refused(int code, string cause)
    {
        Assert.Equal(2, code);
        Assert.Contains(cause, workspace.Output);
        Assert.Empty(workspace.Steps);
        Assert.False(Directory.Exists(workspace.Work));
    }
}
