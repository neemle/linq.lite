using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Generated chains against the size-optimised System.Linq in one process (LINQ-364 to 367).
public sealed class SizeOptDifferentialTests
{
    [Fact]
    public void EveryPairOfWhereAndSelectAnswersAsTheCompactLibraryBehindEveryTerminal()
    {
        AssertSame(SizeOptPrograms.Closed());
    }

    [Fact]
    public void AnOpenChainAnswersAsTheCompactLibraryForValueAndReferenceTypeArguments()
    {
        AssertSame(SizeOptOpenPrograms.Source(SizeOptOpenPrograms.Chains));
    }

    [Fact]
    public void ALongRunOfOpenSelectsDefersFromTheLastValueTypeAsTheCompactLibraryDoes()
    {
        AssertSame(SizeOptPatternPrograms.Source());
    }

    [Fact]
    public void ASkipOrATakeBehindEachClassAndBeforeEachLinkAnswersAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.Counted());
    }

    [Fact]
    public void AnOpenChainWithASkipOrATakeAnswersAsTheCompactLibraryForValueAndReferenceTypeArguments()
    {
        AssertSame(SizeOptOpenPrograms.Source(SizeOptOpenPrograms.Counted));
    }

    [Fact]
    public void AnAppendAPrependAndAConcatAnswerAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.Wrapping());
    }

    [Theory]
    [InlineData("Enumerable.Range(3, source.Length)")]
    [InlineData("Enumerable.Repeat(3, source.Length)")]
    public void AChainOverAGeneratedRootAnswersAsTheCompactLibrary(string root)
    {
        AssertSame(SizeOptPrograms.Generated(root));
    }

    [Theory]
    [InlineData("Enumerable.Range(3, source.Length)")]
    [InlineData("Enumerable.Repeat(3, source.Length)")]
    public void ACountBehindALinkOverAGeneratedRootAnswersAsTheCompactLibrary(string root)
    {
        AssertSame(SizeOptPrograms.GeneratedCounted(root));
    }

    [Theory]
    [InlineData("Enumerable.Range(3, source.Length)")]
    [InlineData("Enumerable.Repeat(3, source.Length)")]
    [InlineData("source")]
    public void AWrapperTheCompactLibraryEnumeratesAnswersAsItDoesWithItsListCapacity(string root)
    {
        AssertSame(SizeOptPrograms.EnumeratedParts(root));
    }

    [Fact]
    public void AnOpenChainOverAGeneratedRootAnswersAsTheCompactLibraryForEachKindOfTypeArgument()
    {
        AssertSame(SizeOptOpenPrograms.Generated(SizeOptOpenPrograms.Chains));
    }

    [Fact]
    public void AnOpenChainOverAGeneratedRootWithACountKeepsOrMovesItAsItsTypeArgumentsSay()
    {
        AssertSame(SizeOptOpenPrograms.Generated(SizeOptOpenPrograms.Counted));
    }

    [Fact]
    public void ATakeOfARangeAnswersAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.Ranged());
    }

    [Fact]
    public void AChainThatEndsInAnAnonymousTypeAnswersAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.Named());
    }

    [Fact]
    public void ASkipOrATakeBehindAnIndexLinkAnswersAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.Indexed());
    }

    [Fact]
    public void LinksBehindAnAppendAPrependOrAConcatAnswerAsTheCompactLibrary()
    {
        AssertSame(SizeOptPrograms.LinksBehindWrappers());
    }

    [Fact]
    public void ACollectionRootAnswersAsTheCompactLibraryBareAndBehindItsLinks()
    {
        AssertSame(SizeOptCollectionPrograms.Source());
    }

    private static void AssertSame(string program)
    {
        var written = ClassicCalls.Of(program);
        var result = ConsumerBuild.Run(written, "-p:UseSizeOptimizedLinq=true", "-p:AllowUnsafeBlocks=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        AssertTheLibrarySideIsNotIntercepted(written, result.ErrorLog);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(SizeOptPrograms.Switched, lines[0].Trim());
        Assert.True(lines[^1].Trim() == "runs True, differences 0", result.Output);
    }

    // A static call is intercepted like the extension form (LINQ-409), and then generated code is compared with itself.
    private static void AssertTheLibrarySideIsNotIntercepted(string written, string errorLog)
    {
        const string pointer = "(delegate*<";
        var source = written.Split('\n');
        Assert.Contains(source, line => line.Contains(pointer, StringComparison.Ordinal));
        var intercepted = BuildDiagnostic.Read(errorLog)
            .Where(found => found.Id == ReportDescriptors.InterceptedId)
            .Select(found => source[found.Line - 1])
            .ToList();
        Assert.Contains(intercepted, line => line.Contains("_fluent(", StringComparison.Ordinal)
            || line.Contains("Note.Compare(", StringComparison.Ordinal));
        Assert.DoesNotContain(intercepted, line => line.Contains(pointer, StringComparison.Ordinal));
    }
}
