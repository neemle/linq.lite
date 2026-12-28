using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 1 (finding F251-2).
public sealed class WrapperFrameworkNameAttackTests
{
    [Theory]
    [InlineData("Append")]
    [InlineData("Prepend")]
    public void AConsumerCompatibilityTypeCannotBreakAValidBuild(
        string operation)
    {
        var source = $$"""
            using System.Linq;

            int[] values = { 1, 2 };
            System.Console.WriteLine(
                values.{{operation}}(3).ToList().Count);

            namespace System.Runtime.InteropServices
            {
                internal static class CollectionsMarshal
                {
                }
            }
            """;

        Assert.Empty(Harness.Build(source, generatorsOn: false));
        Assert.Empty(Harness.Build(source, generatorsOn: true));
    }
}
