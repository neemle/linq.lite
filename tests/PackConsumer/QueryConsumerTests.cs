// A consumer of the packed package whose queries the step after the compiler patches (LINQ-513).
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class QueryConsumerTests(Candidate candidate)
{
    private const string LoseTarget = """
        <Target Name="LoseSymbols" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <Delete Files="@(_DebugSymbolsIntermediatePath)" />
        </Target>
        """;

    private const string SpoilTarget = """
        <Target Name="SpoilAssembly" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <WriteLinesToFile File="@(IntermediateAssembly)" Lines="no assembly" Overwrite="true" />
        </Target>
        """;

    private const string OwnMembers = """
        using System;
        using System.Linq;

        int[] a = { 1, 2, 3 };
        Console.WriteLine((from x in a where x > 1 select x).Count());
        Console.WriteLine(Mine.Off() + " " + new Mine().Closed + " " + Mine.Zero());

        public sealed class Mine
        {
            public bool Closed => false;

            public static bool Off() => false;

            public static int Zero() => 0;
        }
        """;

    // A Release build sets DebugSymbols=false and still writes its PDB, so the step has to run there too.
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    public void AStrictBuildTakesTheQueriesAndTheProgramAnswersAsWithTheGeneratorOff(string configuration)
    {
        using var on = new Consumer(candidate);
        QueryProgram.Write(on, QueryProgram.Strict);
        on.Build(Consumer.App, configuration);
        var written = on.Run(Consumer.App);
        var off = OffAndOn.Once(
            candidate, consumer => QueryProgram.Write(consumer, QueryProgram.Strict), Consumer.App, configuration,
            OffAndOn.Off);

        Assert.Single(Stamps(on));
        Assert.Equal(QueryProgram.Answers(off.Output), QueryProgram.Answers(written));
        Assert.Equal("zero True True", QueryProgram.Zero(written));
        var image = File.ReadAllBytes(Directory
            .EnumerateFiles(on.Folder(Consumer.App, "obj"), "App.dll", SearchOption.AllDirectories)
            .First(file => !file.Contains(Path.DirectorySeparatorChar + "ref", StringComparison.Ordinal)));
        Assert.DoesNotContain(CallTokens.Of(image, "Queries", "Count"), call => call.Framework);
        Assert.DoesNotContain(CallTokens.Of(image, "Queries", "Sum"), call => call.Framework);
    }

    [Fact]
    public void AnOptimisedBuildThatIsNotDeterministicKeepsTheAnswersOfTheConsumersOwnMembers()
    {
        string[] build = ["-p:Configuration=Release", "-p:Deterministic=false"];

        var off = OffAndOn.Once(candidate, Own, Consumer.App, [.. build, OffAndOn.Off]);
        var written = OffAndOn.Once(candidate, Own, Consumer.App, build);

        Assert.Equal(off.Output, written.Output);
        static void Own(Consumer consumer) => consumer.WriteApp(OwnMembers);
    }

    [Fact]
    public void TheStepRunsAfterACompileAndIsSkippedByAnImmediateSecondBuild()
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);
        consumer.Build(Consumer.App);
        var stamp = Stamps(consumer);

        var second = consumer.Build(Consumer.App, "-v:detailed");

        Assert.Single(stamp);
        Assert.Contains("Skipping target \"LinqLiteRewriteQueries\"", second, StringComparison.Ordinal);
        consumer.Dotnet("clean", Consumer.App, "-nodeReuse:false");
        Assert.Empty(Stamps(consumer));
    }

    [Theory]
    [InlineData("-p:LinqLiteQueryRewrite=false")]
    [InlineData("-p:LinqLiteEnabled=false")]
    [InlineData("-p:DebugType=none")]
    [InlineData("-p:Deterministic=false")]
    [InlineData("-p:Configuration=Release;Deterministic=false")]
    [InlineData("-p:Configuration=Release;DebugType=none")]
    public void WhereTheStepCannotWorkNothingIsGeneratedForAQueryAndTheStepDoesNotRun(string property)
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);

        consumer.Build(Consumer.App, property);
        var written = consumer.Run(Consumer.App);

        Assert.Empty(Stamps(consumer));
        Assert.DoesNotContain(
            Directory.EnumerateFiles(consumer.Folder(Consumer.App, "obj"), "*.cs", SearchOption.AllDirectories),
            file => File.ReadAllText(file).Contains("[QuerySiteAttribute(", StringComparison.Ordinal));
        var off = OffAndOn.Once(
            candidate, other => QueryProgram.Write(other, QueryProgram.Strict), Consumer.App, OffAndOn.Off);
        Assert.Equal(QueryProgram.Values(off.Output), QueryProgram.Values(written));
        // With the generator on, the twins are generated and the queries are left to System.Linq.
        var against = property == OffAndOn.Off ? "True True" : "False False";
        Assert.Equal(against, QueryProgram.AgainstTwins(written));
        Assert.Equal("zero False False", QueryProgram.Zero(written));
    }

    [Fact]
    public void AChainTheStepLeavesAnswersAsSystemLinqIsAMessageAndAnErrorUnderStrict()
    {
        using var lenient = new Consumer(candidate);
        LeftAlone(lenient, string.Empty);
        lenient.Build(Consumer.App);
        var left = lenient.Run(Consumer.App);
        var off = OffAndOn.Once(
            candidate, consumer => QueryProgram.Write(consumer, string.Empty), Consumer.App, OffAndOn.Off);
        Assert.Equal(QueryProgram.Values(off.Output), QueryProgram.Values(left));
        // The twins are generated and the left queries are System.Linq's, so each query costs more than its twin.
        Assert.Equal("False False", QueryProgram.AgainstTwins(left));
        Assert.Equal("zero False False", QueryProgram.Zero(left));

        using var strict = new Consumer(candidate);
        LeftAlone(strict, QueryProgram.Strict);
        var start = ChildProcess.Dotnet(strict.Root, ["build", Consumer.App, "-nodeReuse:false",
            "-p:UseSharedCompilation=false"]);
        start.Environment["NUGET_PACKAGES"] = candidate.Packages;
        var result = ChildProcess.Run(start, TimeSpan.FromMinutes(10));

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("LQL0101", result.Text, StringComparison.Ordinal);
    }

    // Something that is no assembly where the step reads one makes the step throw (LINQ-592).
    [Fact]
    public void AStepThatThrowsIsAMessageAndAnErrorUnderStrictOnly()
    {
        using var lenient = new Consumer(candidate);
        Spoiled(lenient, string.Empty);

        var log = lenient.Build(Consumer.App, "-v:detailed");

        Assert.Contains("stay on System.Linq: BadImageFormatException", log, StringComparison.Ordinal);
        using var strict = new Consumer(candidate);
        Spoiled(strict, QueryProgram.Strict);
        var failed = StrictBuildThatFails(strict);
        Assert.Contains("error LQL0101", failed, StringComparison.Ordinal);
        Assert.Contains("stay on System.Linq: BadImageFormatException", failed, StringComparison.Ordinal);
    }

    [Fact]
    public void LeftQueriesOfEveryKindOfSourceAndWithMethodLinksAroundThemAnswerAsSystemLinq()
    {
        using var lenient = new Consumer(candidate);
        LeftProgram.Write(lenient);
        Lose(lenient);
        lenient.Build(Consumer.App);
        var off = OffAndOn.Once(candidate, LeftProgram.Write, Consumer.App, OffAndOn.Off);

        Assert.Equal(off.Output, lenient.Run(Consumer.App));
    }

    private static string[] Stamps(Consumer consumer) =>
        Directory.GetFiles(consumer.Folder(Consumer.App, "obj"), "*.LinqLiteQueries.stamp",
            SearchOption.AllDirectories);

    private string StrictBuildThatFails(Consumer consumer)
    {
        var start = ChildProcess.Dotnet(consumer.Root, ["build", Consumer.App, "-nodeReuse:false",
            "-p:UseSharedCompilation=false"]);
        start.Environment["NUGET_PACKAGES"] = candidate.Packages;
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        var result = ChildProcess.Run(start, TimeSpan.FromMinutes(10));
        Assert.NotEqual(0, result.ExitCode);
        return result.Text;
    }

    private static void Spoiled(Consumer consumer, string properties)
    {
        QueryProgram.Write(consumer, properties);
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", SpoilTarget + "\n</Project>"));
    }

    private static void LeftAlone(Consumer consumer, string properties)
    {
        QueryProgram.Write(consumer, properties);
        Lose(consumer);
    }

    private static void Lose(Consumer consumer)
    {
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", LoseTarget + "\n</Project>"));
    }
}
