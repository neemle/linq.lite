// The patch step in the build shapes a consumer has, each strict and each against the generator-off build (LINQ-514).
using System.Runtime.InteropServices;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class QueryShapeConsumerTests(Candidate candidate)
{
    private const string Keep = """
        <Target Name="KeepUnpatched" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <Copy SourceFiles="@(IntermediateAssembly)" DestinationFiles="$(MSBuildProjectDirectory)/unpatched.bin" />
        </Target>
        """;

    private const string KeepReference = """
        <Target Name="KeepReference" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <Copy SourceFiles="@(IntermediateRefAssembly)" DestinationFiles="$(MSBuildProjectDirectory)/unpatched.ref" />
        </Target>
        """;

    private const string Versions = """
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>
          <ItemGroup>
            <PackageVersion Include="{ID}" Version="[{VERSION}]" />
          </ItemGroup>
        </Project>
        """;

    private const string Other = """
        using System.Linq;

        public static class Queries
        {
            public static int Count(int[] a) => (from x in a where x > 3 select x).Count();

            public static int Sum(int[] a) => (from x in a where x > 1 select x * 5).Sum();

            public static int CountTwin(int[] a) => a.Where(x => x > 3).Count();

            public static int SumTwin(int[] a) => a.Where(x => x > 1).Select(x => x * 5).Sum();
        }
        """;

    [Fact]
    public void ASecondBuildThroughTheCompilerServerPatchesTheNewImage()
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);
        consumer.Compile("build", Consumer.App);
        var before = consumer.Run(Consumer.App);

        consumer.Write("app/Queries.cs", Other);
        consumer.Compile("build", Consumer.App);
        var after = consumer.Run(Consumer.App);

        Assert.NotEqual(QueryProgram.Answers(before), QueryProgram.Answers(after));
        Assert.Equal("zero True True", QueryProgram.Zero(after));

        var idle = consumer.Compile("build", Consumer.App, "-v:detailed");

        Assert.Contains("Skipping target \"CoreCompile\"", idle, StringComparison.Ordinal);
        Assert.Contains("Skipping target \"LinqLiteRewriteQueries\"", idle, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoCleanBuildsGiveOneImageThatDiffersFromTheUnpatchedOneInItsCallsAndGatesOnly()
    {
        var first = Image();
        var second = Image();

        Assert.Equal(first.Patched, second.Patched);
        Assert.Equal(first.Unpatched.Length, first.Patched.Length);
        var operands = CallTokens.All(first.Patched).SelectMany(call => Enumerable.Range(call.Offset, 4)).ToHashSet();
        Assert.All(
            Enumerable.Range(0, first.Patched.Length).Where(at => first.Patched[at] != first.Unpatched[at]),
            at => Assert.True(
                operands.Contains(at) || (first.Unpatched[at], first.Patched[at]) == (0x16, 0x17),
                "byte " + at + " is no call operand and no gate"));
        Assert.NotEqual(first.Unpatched, first.Patched);
    }

    [Theory]
    [InlineData("-p:DebugType=embedded")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release;DebugType=embedded")]
    public void TheQueriesAreTakenUnderThisBuildProperty(string property)
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);

        consumer.Build(Consumer.App, property);
        var written = consumer.Run(Consumer.App);
        var off = OffAndOn.Once(candidate, other => QueryProgram.Write(other, QueryProgram.Strict), Consumer.App,
            property, OffAndOn.Off);

        Assert.Equal(QueryProgram.Answers(off.Output), QueryProgram.Answers(written));
        Assert.Equal("zero True True", QueryProgram.Zero(written));
    }

    [Theory]
    [InlineData("-p:PublishReadyToRun=true")]
    [InlineData("-p:PublishSingleFile=true")]
    [InlineData("-p:PublishTrimmed=true")]
    [InlineData("-p:PublishTrimmed=true", "-p:UseSizeOptimizedLinq=true")]
    public void APublishedProgramAnswersAsWithTheGeneratorOffAndAllocatesNothing(params string[] properties)
    {
        var off = Published([.. properties, OffAndOn.Off]);
        var on = Published(properties);

        Assert.Equal(QueryProgram.Answers(off), QueryProgram.Answers(on));
        Assert.Equal("zero True True", QueryProgram.Zero(on));
    }

    [Fact]
    public void ALibraryWithAQueryIsPatchedUnderItsApplication()
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);
        File.Delete(Path.Join(consumer.Root, "app", "Queries.cs"));
        consumer.WriteProject(Consumer.Library, QueryProgram.Strict, consumer.Reference);
        consumer.Write("lib/Queries.cs", QueryProgram.Queries);
        var library = Path.Join(consumer.Root, Consumer.Library);
        File.WriteAllText(library, File.ReadAllText(library).Replace("</Project>", KeepReference + "\n</Project>"));
        consumer.WriteProject(Consumer.App, "<OutputType>Exe</OutputType>",
            "<ProjectReference Include=\"../lib/Lib.csproj\" />");

        consumer.Build(Consumer.App);
        var written = consumer.Run(Consumer.App);
        var reference = File.ReadAllBytes(Directory
            .EnumerateFiles(consumer.Folder(Consumer.Library, "obj"), "Lib.dll", SearchOption.AllDirectories)
            .Single(file => file.Contains(Path.DirectorySeparatorChar + "refint" + Path.DirectorySeparatorChar,
                StringComparison.Ordinal)));
        var compiled = File.ReadAllBytes(Path.Join(consumer.Root, "lib", "unpatched.ref"));
        consumer.Build(Consumer.App, "--no-incremental", OffAndOn.Off);

        Assert.Equal(compiled, reference);
        Assert.Equal(QueryProgram.Answers(consumer.Run(Consumer.App)), QueryProgram.Answers(written));
        Assert.Equal("zero True True", QueryProgram.Zero(written));
    }

    [Fact]
    public void ACentrallyManagedConsumerTakesItsQueries()
    {
        using var consumer = new Consumer(candidate);
        Central(consumer);

        var log = consumer.Build(Consumer.App);
        var written = consumer.Run(Consumer.App);
        var off = OffAndOn.Once(candidate, Central, Consumer.App, OffAndOn.Off);

        Assert.Contains(" 0 Warning(s)", log, StringComparison.Ordinal);
        Assert.Equal(QueryProgram.Answers(off.Output), QueryProgram.Answers(written));
        Assert.Equal("zero True True", QueryProgram.Zero(written));
    }

    // An SDK channel above 10 adds its own target beside net10.0, so two targets at the floor or above are patched.
    [Fact]
    public void EachTargetAtTheFloorOrAboveIsPatchedAndOneBelowItStandsDown()
    {
        var targets = new[] { "net9.0", "net10.0", "net" + Environment.Version.Major + ".0" }.Distinct().ToArray();
        using var written = Targeting(targets);
        written.Build(Consumer.App);
        using var off = Targeting(targets);
        off.Build(Consumer.App, OffAndOn.Off);

        foreach (var target in targets)
        {
            var below = target == "net9.0";
            var printed = Run(written, target);

            Assert.Equal(QueryProgram.Answers(Run(off, target)), QueryProgram.Answers(printed));
            Assert.Equal(below, written.Generated(Consumer.App, "generated/" + target) == 0);
            Assert.Equal(below ? "zero False False" : "zero True True", QueryProgram.Zero(printed));
        }
    }

    // Queries a consumer can hold under every analyzer rule; the last line says whether a warm call allocated.
    private const string Analysed = """
        using System;
        using System.Linq;

        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(Consumer.Own.Queries.Count(a));
        Console.WriteLine(Consumer.Own.Queries.Sum(a));
        for (var warm = 0; warm < 3; warm++)
        {
            Consumer.Own.Queries.Count(a);
            Consumer.Own.Queries.Sum(a);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        Consumer.Own.Queries.Count(a);
        Consumer.Own.Queries.Sum(a);
        var after = GC.GetAllocatedBytesForCurrentThread();
        Console.WriteLine(after == before);

        namespace Consumer.Own
        {
            internal static class Queries
            {
                public static int Count(int[] a) => (from x in a where x > 2 select x).Count();

                public static int Sum(int[] a) => (from x in a where x > 1 select x * 3).Sum();
            }
        }
        """;

    // The settings of StrictConsumerTests: every analyzer rule and an interceptors namespace of the consumer's own.
    [Fact]
    public void UnderEveryAnalyzerRuleTheQueriesAreTakenAndTheBuildStaysClean()
    {
        const string properties = QueryProgram.Strict + "<AnalysisLevel>latest-all</AnalysisLevel>"
            + "<InterceptorsNamespaces>$(InterceptorsNamespaces);Consumer.Own</InterceptorsNamespaces>";

        var off = OffAndOn.Once(
            candidate, consumer => consumer.WriteApp(Analysed, properties), Consumer.App, OffAndOn.Off);
        var written = OffAndOn.Once(candidate, consumer => consumer.WriteApp(Analysed, properties), Consumer.App);

        Assert.Equal(["3", "42", "True"], written.Output.Split(Environment.NewLine,
            StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(["3", "42"], off.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[..2]);
        Assert.NotEqual(0, written.Generated);
    }

    [Fact]
    public void ADesignTimeBuildRunsNoStep()
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);
        consumer.Dotnet("restore", Consumer.App);

        // A design-time build makes no folder for the generated files the consumer asks to have written.
        consumer.Dotnet("build", Consumer.App, "--no-restore", "-nodeReuse:false", "-p:DesignTimeBuild=true",
            "-p:EmitCompilerGeneratedFiles=false", "-p:UseSharedCompilation=false");

        Assert.Empty(Directory.GetFiles(consumer.Folder(Consumer.App, "obj"), "*.LinqLiteQueries.stamp",
            SearchOption.AllDirectories));
    }

    private static string Run(Consumer consumer, string target) => consumer.Dotnet(
        "--roll-forward", "Major", Path.Join(consumer.Folder(Consumer.App, "bin"), "Debug", target, "App.dll"));

    private Consumer Targeting(string[] targets)
    {
        var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict + "<TargetFramework></TargetFramework><TargetFrameworks>"
            + string.Join(';', targets) + "</TargetFrameworks><CheckEolTargetFramework>false</CheckEolTargetFramework>"
            + "<CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)generated/$(TargetFramework)"
            + "</CompilerGeneratedFilesOutputPath>");
        return consumer;
    }

    private void Central(Consumer consumer)
    {
        QueryProgram.Write(consumer, QueryProgram.Strict);
        consumer.Write("Directory.Packages.props",
            Versions.Replace("{ID}", candidate.Id).Replace("{VERSION}", candidate.Version));
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project)
            .Replace(consumer.Reference, "<PackageReference Include=\"" + candidate.Id + "\" />"));
    }

    private (byte[] Patched, byte[] Unpatched) Image()
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer,
            QueryProgram.Strict + "<PathMap>$(MSBuildProjectDirectory)=/source</PathMap>");
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", Keep + "\n</Project>"));
        consumer.Build(Consumer.App);
        var patched = Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single();
        return (File.ReadAllBytes(patched),
            File.ReadAllBytes(Path.Join(consumer.Root, "app", "unpatched.bin")));
    }

    private string Published(string[] properties)
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict);
        var output = Path.Join(consumer.Root, "published");
        consumer.Compile("publish", Consumer.App,
        [
            "-r", RuntimeInformation.RuntimeIdentifier, "--self-contained", "-o", output,
            "-p:UseSharedCompilation=false", .. properties,
        ]);
        var program = Path.Join(output, OperatingSystem.IsWindows() ? "App.exe" : "App");
        var result = ChildProcess.Run(
            new System.Diagnostics.ProcessStartInfo(program) { WorkingDirectory = output }, TimeSpan.FromMinutes(1));

        Assert.True(result.ExitCode == 0, result.Text);
        return result.Output;
    }
}
