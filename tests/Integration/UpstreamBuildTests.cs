using LinqLite.Generator;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UpstreamBuildTests : IDisposable
{
    private const string Program = """
        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        Console.WriteLine(a.Where(x => x > 1).Where(x => x < 5).Count());
        Console.WriteLine(a.Where(x => x > 1).Cast<int>().Count());
        Console.WriteLine((from x in a where x > 1 select x * 2).Count());
        // The query above is taken by the query step; a hidden line has no place it can be recorded at.
        #line hidden
        Console.WriteLine((from x in a where x > 2 select x).Count());
        #line default
        """;

    private readonly UpstreamWorkspace workspace = new();

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, "Neemle.LinqLite.9.9.9.nupkg")]
    [InlineData(true, "Neemle.LinqLite.9.9.9.nupkg")]
    [InlineData(true, "Other.1.0.0.nupkg")]
    public void AnythingButTheOnePackageOfTheRepositoryIsRefusedWithItsName(bool own, string? other)
    {
        if (!own)
        {
            File.Delete(workspace.Package);
        }

        if (other is not null)
        {
            File.WriteAllText(Path.Join(workspace.Root, "artifacts", other), "");
        }

        Assert.Equal(2, workspace.Run("main"));
        Assert.Contains(Path.GetFileName(workspace.Package), workspace.Output);
        Assert.Empty(workspace.Steps);
        Assert.False(Directory.Exists(workspace.Work));
    }

    [Theory]
    [InlineData("4.5.6", "", "4.5.6")]
    [InlineData("4.5.6", "rc.2", "4.5.6-rc.2")]
    public void ThePackageNameAndVersionAreThoseOfThePackageProject(string prefix, string suffix, string version)
    {
        using var own = new UpstreamWorkspace(prefix, suffix);
        var name = "Neemle.LinqLite." + version + ".nupkg";
        var package = Path.Join(own.Root, "artifacts", name);
        File.Delete(package);

        Assert.Equal(2, own.Run("release/10.0"));
        Assert.Contains(name, own.Output);

        File.WriteAllText(package, "");

        Assert.Equal(0, own.Run("release/10.0"));
        var builds = own.Steps.Where(step => step.File == "dotnet" && step.Arguments[0] == "build").ToList();
        Assert.Equal(2, builds.Count);
        Assert.All(builds,
            build => Assert.Contains("-p:LinqLitePackageVersion=" + version, build.Arguments));
    }

    [Fact]
    public void TheAttributesAreCountedInEveryGeneratedSourceAndNowhereElse()
    {
        workspace.WriteReport();
        var generated = Directory.CreateDirectory(Path.Join(workspace.Root, "gen")).FullName;
        var deeper = Directory.CreateDirectory(Path.Join(generated, "Generator", "Kind")).FullName;
        File.WriteAllText(Path.Join(generated, "a.cs"), """
            [InterceptsLocation(1, "x")]
            [InterceptsLocation(1, "y")]
            class InterceptsLocationAttribute { public InterceptsLocationAttribute(int version) { } }
            """);
        File.WriteAllText(Path.Join(deeper, "b.cs"),
            "[global::System.Runtime.CompilerServices.InterceptsLocation(1, \"z\")]\n");
        File.WriteAllText(Path.Join(deeper, "c.txt"), "[InterceptsLocation(1, \"not a source\")]\n");

        var sites = UpstreamReport.Read(Path.Join(workspace.Work, "on", "report.sarif"), generated);

        Assert.Equal(3, sites!.Attributes);
    }

    [Fact]
    public void TheTwoBuildsDifferOnlyInTheSwitchTheFolderAndTheReport()
    {
        Assert.Equal(0, workspace.Run("release/10.0"));

        var builds = workspace.Steps.Where(step => step.File == "dotnet" && step.Arguments[0] == "build").ToList();
        Assert.Equal(2, builds.Count);
        Assert.All(builds, build =>
        {
            Assert.Equal(workspace.Glue, build.Directory);
            Assert.Equal(Path.Join(workspace.Work, "packages"), build.Variables["NUGET_PACKAGES"]);
            Assert.Contains("-nodeReuse:false", build.Arguments);
            Assert.Contains("-p:UseSharedCompilation=false", build.Arguments);
            Assert.Contains("-p:LinqLitePackageVersion=" + workspace.PackageVersion, build.Arguments);
        });
        string[] off = [Path.Join(workspace.Work, "off", "artifacts"), "-p:LinqLiteEnabled=false"];
        string[] on =
        [
            Path.Join(workspace.Work, "on", "artifacts"), "-p:LinqLiteEnabled=true",
            "-p:UpstreamReport=" + Path.Join(workspace.Work, "on", "report.sarif"),
        ];
        Assert.Equal(off, builds[0].Arguments.Except(builds[1].Arguments));
        Assert.Equal(on, builds[1].Arguments.Except(builds[0].Arguments));
    }

    [Theory]
    [InlineData("release/10.0", 1)]
    [InlineData("main", 0)]
    public void AFailedBuildWithTheGeneratorOffIsAFailureOnlyWhereTheBranchMustBuild(string branch, int expected)
    {
        var log = string.Join('\n', Enumerable.Range(1, 30).Select(i => $"A.cs(1,1): error CS{i:0000}: no"));
        workspace.Answer = step => IsBuild(step, false) ? new ProcessResult(1, log + "\n" + log, "") : null;

        Assert.Equal(expected, workspace.Run(branch));

        Assert.Contains("not built with the generator off", workspace.Output);
        Assert.Contains("call sites: not measured", workspace.Output);
        Assert.Equal(20, workspace.Output.Split("error CS").Length - 1);
        Assert.Contains("error CS0020", workspace.Output);
        Assert.DoesNotContain(workspace.Steps, step => IsBuild(step, true));
    }

    [Theory]
    [InlineData(true, "call sites: 10 total, 4 intercepted, 6 not intercepted (NoTerminal 5, QuerySyntax 1), ")]
    [InlineData(false, "call sites: not measured")]
    public void ABuildThatOnlyTheGeneratorBreaksIsADefectAndStillGivesTheNumbersItHas(bool reported, string sites)
    {
        workspace.Answer = step =>
        {
            if (!IsBuild(step, true))
            {
                return null;
            }

            if (reported)
            {
                workspace.WriteReport();
            }

            return new ProcessResult(1, "A.cs(1,1): error CS0001: broken\n", "");
        };

        Assert.Equal(0, workspace.Run("release/10.0"));

        Assert.Contains("DEFECT: the generator breaks the build", workspace.Output);
        Assert.Contains("A.cs(1,1): error CS0001: broken", workspace.Output);
        Assert.Contains(sites, workspace.Output);
    }

    [Fact]
    public void ABuildThatSucceedsWithoutAReportIsAFailureOfTheToolThatNamesTheCause()
    {
        const string cause = "warning CS8785: Generator failed";
        workspace.Answer = step => IsBuild(step, true) ? new ProcessResult(0, cause + "\n", "") : null;

        var failure = Assert.Throws<ToolFailure>(() => workspace.Run("release/10.0"));

        Assert.Contains("without an interception report", failure.Message);
        Assert.Contains(cause, failure.Message);
    }

    [Fact]
    public void ABuildStoppedAtItsLimitSaysSo()
    {
        var result = UpstreamBuildResult.From(new ProcessResult(ProcessRunner.LimitExitCode, "Restoring\n", ""));

        Assert.False(result.Built);
        Assert.Equal(["the build was stopped at its time limit", "Restoring"], result.Errors);
    }

    [Fact]
    public void TheNumbersOfARealErrorLogAreThoseOfItsEntries()
    {
        var build = ConsumerBuild.Run(Program);
        Assert.True(build.ExitCode == 0, build.BuildLog);
        var report = Path.Join(workspace.Root, "report.sarif");
        var generated = Directory.CreateDirectory(Path.Join(workspace.Root, "gen")).FullName;
        File.WriteAllText(report, build.ErrorLog);
        foreach (var (index, text) in build.GeneratedFiles.Index())
        {
            File.WriteAllText(Path.Join(generated, $"{index}.cs"), text);
        }

        var sites = UpstreamReport.Read(report, generated);

        var entries = BuildDiagnostic.Read(build.ErrorLog).ToLookup(entry => entry.Id);
        var intercepted = entries[ReportDescriptors.InterceptedId].Count();
        var refused = entries[ReportDescriptors.RefusedId].Count();
        Assert.NotNull(sites);
        Assert.True(intercepted > 0 && refused > 0, build.ErrorLog);
        Assert.Equal((intercepted + refused, intercepted), (sites.Total, sites.Intercepted));
        Assert.Equal(refused, sites.Reasons.Values.Sum());
        Assert.Equal(1, sites.Reasons["QuerySyntax"]);
        Assert.True(sites.Attributes >= intercepted, $"{sites.Attributes} attributes");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{\"runs\":[{\"results\":[")]
    [InlineData("{\"runs\":[{\"results\":[]}]}")]
    public void ALogThatIsMissingCutShortOrWithoutTheSummaryGivesNoNumbers(string? log)
    {
        var report = Path.Join(workspace.Root, "report.sarif");
        if (log is not null)
        {
            File.WriteAllText(report, log);
        }

        Assert.Null(UpstreamReport.Read(report, workspace.Root));
    }

    // Provenance: LINQ-393, FULL, round 1.
    [Fact]
    public void TheFirstTwentyErrorsIncludeUncodedMsBuildErrors()
    {
        TestContext.Current.CancellationToken.ThrowIfCancellationRequested();

        const string first =
            "NuGet.targets(174,5): error : Unable to load the service index.";

        var coded = Enumerable.Range(1, 20)
            .Select(i => $"A.cs(1,1): error CS{i:0000}: failure");
        var log = string.Join('\n', coded.Prepend(first));

        workspace.Answer = step => IsBuild(step, false)
            ? new ProcessResult(1, log, "")
            : null;

        Assert.Equal(1, workspace.Run("release/10.0"));
        Assert.Contains(first, workspace.Output);
        Assert.Contains("error CS0019", workspace.Output);
        Assert.DoesNotContain("error CS0020", workspace.Output);
    }

    // Provenance: LINQ-393, FULL, round 2.
    [Fact]
    public void AWarningMentioningAnErrorDoesNotDisplaceTheTwentiethError()
    {
        TestContext.Current.CancellationToken.ThrowIfCancellationRequested();

        const string warning =
            "A.cs(1,10): warning CS1030: #warning: 'Temporary workaround for error: invalid input'";

        var errors = Enumerable.Range(1, 20)
            .Select(i => $"A.cs({i + 1},1): error CS0103: The name 'missing{i}' does not exist in the current context");

        var log = string.Join('\n', errors.Prepend(warning));

        workspace.Answer = step => IsBuild(step, false)
            ? new ProcessResult(1, log, "")
            : null;

        Assert.Equal(1, workspace.Run("release/10.0"));
        Assert.Contains("missing20", workspace.Output);
        Assert.DoesNotContain(warning, workspace.Output);
    }

    public void Dispose()
    {
        workspace.Dispose();
    }

    private static bool IsBuild(UpstreamStep step, bool on) =>
        step.Arguments[0] == "build" && step.Arguments.Contains("-p:LinqLiteEnabled=" + (on ? "true" : "false"));
}
