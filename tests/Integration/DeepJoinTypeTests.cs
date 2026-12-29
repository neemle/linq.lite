// Provenance: LINQ-574, FULL, round 1.
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DeepJoinTypeTests
{
    [Theory]
    [InlineData(65)]
    [InlineData(200)]
    public void DeepJoinKeyIsRefusedInIsolation(int depth)
    {
        var cancellation = TestContext.Current.CancellationToken;
        cancellation.ThrowIfCancellationRequested();

        var key = string.Concat(Enumerable.Repeat("List<", depth))
            + "int" + new string('>', depth);

        var program = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] a = [1, 2];
            int[] b = [1, 2];
            var key = new {{key}}();

            Console.WriteLine(a.Join(b, x => key, y => key,
                (x, y) => x + y).ToList().Count);
            Console.WriteLine(a.Where(x => x > 0).Count());
            """;

        var classic = Harness.Classic(program);
        Assert.DoesNotContain(classic.Diagnostics,
            d => d.Severity == DiagnosticSeverity.Error);
        Assert.Null(classic.Failure);

        cancellation.ThrowIfCancellationRequested();
        var run = Harness.Report(program);

        Assert.DoesNotContain(run.Result.Diagnostics,
            d => d.Id == "CS8785"
                || d.Severity == DiagnosticSeverity.Error);
        Assert.Null(run.Result.Failure);
        Assert.Equal(classic.Output, run.Result.Output);

        var chains = ReportReader.Chains(run.Report);
        Assert.Equal(
            [ReportDescriptors.RefusedId, ReportDescriptors.InterceptedId],
            chains.Select(chain => chain.Id));
        Assert.False(string.IsNullOrWhiteSpace(chains[0].Reason));
    }
}
