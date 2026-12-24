using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 2 (finding F251-5).
public sealed class WrapperAttributeCollisionAttackTests
{
    [Theory]
    [InlineData("System.Runtime.CompilerServices", "MethodImpl", "Append")]
    [InlineData("System.Runtime.CompilerServices", "MethodImpl", "Prepend")]
    [InlineData("System.Runtime.InteropServices", "StructLayout", "Append")]
    [InlineData("System.Runtime.InteropServices", "StructLayout", "Prepend")]
    public void AConsumerAttributeCannotBreakAValidBuild(
        string space,
        string name,
        string operation)
    {
        var source = $$"""
            using System.Linq;

            int[] values = { 1, 2 };
            System.Console.WriteLine(
                values.{{operation}}(3).ToList().Count);

            namespace {{space}}
            {
                internal sealed class {{name}} : global::System.Attribute
                {
                    public {{name}}(object value) { }
                }
            }
            """;

        Assert.Empty(Harness.Build(source, generatorsOn: false));
        Assert.Empty(Harness.Build(source, generatorsOn: true));
    }
}
