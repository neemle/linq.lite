// Provenance: LINQ-376, FULL, round 1.
using System.Collections.Generic;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootAliasBuildTests
{
    [Fact]
    public void AliasInAnotherFilePreservesConsumerBuild()
    {
        var files = new Dictionary<string, string>
        {
            ["Program.cs"] = """
                int[] a = [1];
                Console.WriteLine(a.Take(1).Count());
                Other.Run();
                """,
            ["Other.cs"] = """
                using Neemle = System.Console;

                static class Other
                {
                    public static void Run() => Neemle.WriteLine(1);
                }
                """
        };

        var result = OffAndOn.Run(files);

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(1, OffAndOn.Lines(
            result, "Refused [ReservedNameTaken]"));
    }
}
