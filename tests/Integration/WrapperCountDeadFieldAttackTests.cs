using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 1 (finding F251-4).
public sealed class WrapperCountDeadFieldAttackTests
{
    [Theory]
    [InlineData("Append", "_append0")]
    [InlineData("Prepend", "_prepend0")]
    public void CountEvaluatesTheItemWithoutKeepingAnUnreadField(
        string operation,
        string field)
    {
        var source = $$"""
            using System;
            using System.Linq;

            Payload[] values = Array.Empty<Payload>();
            Console.WriteLine(values.{{operation}}(Make()).Count());

            static Payload Make()
            {
                Console.WriteLine("evaluated");
                return default;
            }

            [System.Runtime.InteropServices.StructLayout(
                System.Runtime.InteropServices.LayoutKind.Sequential,
                Size = 4096)]
            struct Payload
            {
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(
            "evaluated" + Environment.NewLine +
            "1" + Environment.NewLine,
            result.Output);

        Assert.All(
            result.GeneratedSources,
            text => Assert.DoesNotContain(
                field, text, StringComparison.Ordinal));
    }
}
