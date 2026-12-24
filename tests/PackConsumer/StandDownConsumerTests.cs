// The System.Linq the application runs, set by the package or by the consumer, with the generator off and on.
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class StandDownConsumerTests(Candidate candidate)
{
    private const string Compact = "-p:UseSizeOptimizedLinq=true";

    private const string CompactProperty = "<UseSizeOptimizedLinq>true</UseSizeOptimizedLinq>";

    [Theory]
    [InlineData("project file")]
    [InlineData("Directory.Build.props")]
    public void AConsumerThatTurnsTheCompactLinqOnGetsItWithTheGeneratorOffAndOn(string place)
    {
        var inProject = place == "project file";

        void Write(Consumer consumer)
        {
            WriteApp(consumer, inProject ? CompactProperty : string.Empty);
            if (!inProject)
            {
                consumer.Write("Directory.Build.props",
                    "<Project><PropertyGroup>" + CompactProperty + "</PropertyGroup></Project>");
            }
        }

        var compact = OffAndOn.Run(candidate, Write, Consumer.App);

        Assert.NotEqual(0, compact.Generated);
        Assert.StartsWith(StandDownPrograms.Switched, compact.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AConsumerThatSetsNothingGetsTheSpeedOptimisedLinqAndTheCommandLineStillWins()
    {
        static void Write(Consumer consumer) => WriteApp(consumer, string.Empty);

        var unset = OffAndOn.Run(candidate, Write, Consumer.App);
        var off = OffAndOn.Once(candidate, Write, Consumer.App, OffAndOn.Off, Compact);
        var compact = OffAndOn.Once(candidate, Write, Consumer.App, Compact);

        Assert.NotEqual(0, unset.Generated);
        Assert.NotEqual(0, compact.Generated);
        Assert.StartsWith(StandDownPrograms.Unswitched, unset.Output, StringComparison.Ordinal);
        Assert.StartsWith(StandDownPrograms.Switched, compact.Output, StringComparison.Ordinal);
        Assert.Equal(off.Output, compact.Output);
        Assert.NotEqual(
            unset.Output[StandDownPrograms.Unswitched.Length..],
            compact.Output[StandDownPrograms.Switched.Length..]);
    }

    // The props do not reach the application, so the library's generated code follows its host's setting.
    [Fact]
    public void ALibraryWithAPrivateReferenceStandsDownUnderACompactHost()
    {
        void Write(Consumer consumer)
        {
            var reference = consumer.Reference.Replace(" />", " PrivateAssets=\"all\" />", StringComparison.Ordinal);
            consumer.WriteProject(Consumer.Library, string.Empty, reference);
            consumer.Write("lib/Shared.cs", StandDownPrograms.Library);
            consumer.WriteProject(Consumer.App, "<OutputType>Exe</OutputType>" + CompactProperty,
                "<ProjectReference Include=\"../lib/Lib.csproj\" />");
            consumer.Write("app/Program.cs", StandDownPrograms.Caller);
        }

        var library = OffAndOn.Run(candidate, Write, Consumer.Library);

        Assert.NotEqual(0, library.Generated);
        Assert.StartsWith(StandDownPrograms.Switched, library.Output, StringComparison.Ordinal);
    }

    private static void WriteApp(Consumer consumer, string properties)
    {
        consumer.WriteApp(StandDownPrograms.Caller, properties);
        consumer.Write("app/Shared.cs", StandDownPrograms.Library);
    }
}
