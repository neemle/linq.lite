using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class TargetFrameworkConsumerTests(Candidate candidate)
{
    private const string Rule = "\"ruleId\": \"LQL0004\"";

    private const string ReportOn = "is_global = true\ndotnet_diagnostic.LQL0004.severity = suggestion\n";

    private const string Reported =
        "<CheckEolTargetFramework>false</CheckEolTargetFramework>"
        + "<ErrorLog>$(MSBuildProjectDirectory)/report-$(TargetFramework).sarif</ErrorLog>";

    private const string Both =
        "<TargetFramework></TargetFramework><TargetFrameworks>net9.0;net10.0</TargetFrameworks>"
        + "<CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)generated/$(TargetFramework)"
        + "</CompilerGeneratedFilesOutputPath>" + Reported;

    [Theory]
    [InlineData("net9.0", ".NETCoreApp v9.0")]
    [InlineData("net8.0", ".NETCoreApp v8.0")]
    public void AnExecutableBelowTheFloorIsNotInterceptedAndTheReportNamesItsTarget(string framework, string target)
    {
        using var off = Executable("<TargetFramework>" + framework + "</TargetFramework>" + Reported);
        off.Build(Consumer.App, OffAndOn.Off);
        using var written = Executable("<TargetFramework>" + framework + "</TargetFramework>" + Reported);
        written.Build(Consumer.App);

        Assert.Equal(0, written.Generated(Consumer.App));
        Assert.Equal(Run(off, framework), Run(written, framework));
        Assert.DoesNotContain(Rule, Report(off, Consumer.App, framework), StringComparison.Ordinal);
        AssertNamed(Report(written, Consumer.App, framework), target);
    }

    [Fact]
    public void ANetStandardLibraryIsNotInterceptedAndTheReportNamesItsTarget()
    {
        using var off = LibraryUnderAnApplication();
        off.Build(Consumer.App, OffAndOn.Off);
        using var written = LibraryUnderAnApplication();
        written.Build(Consumer.App);

        Assert.Equal(0, written.Generated(Consumer.Library));
        Assert.Equal(off.Run(Consumer.App), written.Run(Consumer.App));
        AssertNamed(Report(written, Consumer.Library, "netstandard2.0"), ".NETStandard v2.0");
    }

    [Fact]
    public void AMultiTargetBuildInterceptsForNet10OnlyAndPrintsTheSameOnBoth()
    {
        using var off = Executable(Both);
        off.Build(Consumer.App, OffAndOn.Off);
        using var written = Executable(Both);
        written.Build(Consumer.App);

        Assert.Equal(0, written.Generated(Consumer.App, "generated/net9.0"));
        Assert.NotEqual(0, written.Generated(Consumer.App, "generated/net10.0"));
        var expected = Run(off, "net9.0");
        Assert.NotEmpty(expected);
        Assert.Equal(expected, Run(written, "net9.0"));
        Assert.Equal(expected, Run(off, "net10.0"));
        Assert.Equal(expected, Run(written, "net10.0"));
        AssertNamed(Report(written, Consumer.App, "net9.0"), ".NETCoreApp v9.0");
        Assert.DoesNotContain(Rule, Report(written, Consumer.App, "net10.0"), StringComparison.Ordinal);
    }

    private static void AssertNamed(string report, string target)
    {
        Assert.Equal(2, report.Split(Rule).Length);
        Assert.Contains("the target framework " + target + " is not supported", report, StringComparison.Ordinal);
    }

    private static string Report(Consumer consumer, string project, string framework) =>
        File.ReadAllText(Path.Join(consumer.Folder(project, string.Empty), "report-" + framework + ".sarif"));

    private static string Run(Consumer consumer, string framework)
    {
        var output = Path.Join(consumer.Folder(Consumer.App, "bin"), "Debug", framework);
        consumer.AssertNoBuildAssembly(output);
        return consumer.Dotnet("--roll-forward", "Major", Path.Join(output, "App.dll"));
    }

    private Consumer Executable(string properties)
    {
        var consumer = new Consumer(candidate);
        consumer.Write(".globalconfig", ReportOn);
        consumer.WriteApp(ListChainPrograms.Every(5), properties);
        return consumer;
    }

    private Consumer LibraryUnderAnApplication()
    {
        var consumer = new Consumer(candidate);
        consumer.Write(".globalconfig", ReportOn);
        consumer.WriteProject(
            Consumer.Library,
            "<TargetFramework>netstandard2.0</TargetFramework><LangVersion>latest</LangVersion>" + Reported,
            consumer.Reference);
        consumer.Write("lib/Shared.cs", ListChainPrograms.Library(5));
        consumer.WriteProject(Consumer.App, "<OutputType>Exe</OutputType>",
            "<ProjectReference Include=\"../lib/Lib.csproj\" />");
        consumer.Write("app/Program.cs", ListChainPrograms.Caller("WhereSelectSum", 3));
        return consumer;
    }
}
