using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// The SDK's preview analyzer reads generated files, so only a real build shows what it says of them.
public sealed class PreviewFeatureTypeTests
{
    private const string Program = """
        #pragma warning disable CA2252
        using System.Runtime.Versioning;

        Console.WriteLine(new[] { new Fresh() }.Where(x => true).Select(x => x).ToList().Count);
        Console.WriteLine(new[] { new Fresh(), new Fresh() }.OrderBy(x => 1).ToArray().Length);
        Console.WriteLine(new List<List<Fresh>> { new() }.Where(x => true).Count());
        Console.WriteLine(new[] { new Outer.Inner() }.Where(x => true).First() != null);
        Console.WriteLine(new[] { 1, 2 }.Select(x => new Fresh()).Where(x => true).Count());
        Run.Chains(new[] { 1, 2 });

        static class Run
        {
            public static void Chains<T>(T[] values) =>
                Console.WriteLine(values.Select(x => new Fresh()).Where(x => true).ToArray().Length);
        }

        [RequiresPreviewFeatures]
        class Fresh
        {
        }

        [RequiresPreviewFeatures]
        class Outer
        {
            public class Inner
            {
            }
        }
        #pragma warning restore CA2252
        """;

    [Fact]
    public void AChainOverATypeThatRequiresPreviewFeaturesBuildsAndIsIntercepted()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(
            ["1", "2", "1", "True", "2", "2"],
            result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(5, Count(result.ErrorLog, ReportDescriptors.InterceptedId));
        var left = Assert.Single(
            result.ErrorLog.Split('\n'), line => line.Contains("Refused [", StringComparison.Ordinal));
        Assert.Contains("[LinkOutsideUnitTable] OrderBy.ToArray at link OrderBy", left, StringComparison.Ordinal);
    }

    private static int Count(string log, string id) =>
        log.Split('\n').Count(line => line.Contains("\"ruleId\": \"" + id + "\"", StringComparison.Ordinal));
}
