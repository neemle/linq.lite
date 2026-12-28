using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Roots of the collection differential under the size-optimised System.Linq, generator off and on.
public sealed class SizeOptRootTests
{
    private const string Switch = "Console.WriteLine(\"size-optimised \" + (AppContext.TryGetSwitch(\n"
        + "    \"System.Linq.Enumerable.IsSizeOptimized\", out var on) && on));\n";

    private static readonly string[] Chains =
        ["", "W", "S", "X", "Y", "K", "T", "WS", "SW", "WK", "KT", "A", "P", "C", "D"];

    [Theory]
    [InlineData("Dictionary")]
    [InlineData("String")]
    [InlineData("ImmutableArray")]
    [InlineData("ArraySegment")]
    [InlineData("int[,].Cast")]
    [InlineData("int[,].OfType")]
    [InlineData("int[,,].Cast")]
    [InlineData("object?[,].OfType")]
    public void ARootAnswersAsTheSizeOptimisedSystemLinqDoes(string name)
    {
        var root = CollectionCases.All.Single(candidate => candidate.Name == name);
        var sites = CollectionPrograms.Chosen(root, Chains);
        var makers = "Func<" + root.Type + ">[] makers";
        var program = CollectionPrograms.Source(root, sites)
            .Replace(makers, Switch + makers, StringComparison.Ordinal);

        var result = OffAndOn.Run(program, "-p:UseSizeOptimizedLinq=true");

        Assert.StartsWith("size-optimised True", result.Output, StringComparison.Ordinal);
        var lines = program.Split('\n');
        var taken = BuildDiagnostic.Read(result.ErrorLog)
            .Where(found => found.Id == ReportDescriptors.InterceptedId)
            .Select(found => found.Line - 1)
            .Where(at => lines[at].StartsWith("H.Site(", StringComparison.Ordinal))
            .Distinct()
            .Count();
        Assert.Equal(sites.Count, taken);
    }
}
