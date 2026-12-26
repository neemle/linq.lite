using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// A type nested deeper than the generated document can hold is refused for its chain alone.
public sealed class DeepTypeTests
{
    // The argument of Where is one level above its element, and the list of ToList is one level above it too.
    [Fact]
    public void TheDeepestTypeThatIsAcceptedRenders()
    {
        var run = Harness.Report(Program(TypeText.Deepest - 2));

        AssertBuilt(run.Result);
        Assert.All(ReportReader.Chains(run.Report),
            chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
    }

    [Theory]
    [InlineData(TypeText.Deepest)]
    [InlineData(200)]
    public void ADeeperTypeIsRefusedAndTheOtherChainStaysIntercepted(int lists)
    {
        var run = Harness.Report(Program(lists));

        AssertBuilt(run.Result);
        Assert.Equal(
            [ReportDescriptors.RefusedId, ReportDescriptors.InterceptedId],
            ReportReader.Chains(run.Report).Select(chain => chain.Id));
    }

    private static string Program(int lists)
    {
        var element = string.Concat(Enumerable.Repeat("List<", lists)) + "int" + new string('>', lists);
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var deep = Array.Empty<{{element}}>();
            int[] numbers = [1, -2, 3];
            Console.WriteLine(deep.Where(x => x.Count > 0).ToList().Count);
            Console.WriteLine(numbers.Where(x => x > 0).Count());
            """;
    }

    private static void AssertBuilt(HarnessResult run)
    {
        Assert.DoesNotContain(run.Diagnostics,
            one => one.Id == "CS8785" || one.Severity == DiagnosticSeverity.Error);
        Assert.Null(run.Failure);
    }
}
