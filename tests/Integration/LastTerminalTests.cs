using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LastTerminalTests
{
    private static readonly string[] Terminals = ["Last", "LastOrDefault"];

    public static TheoryData<string, int, string> ClosedCases()
    {
        var data = new TheoryData<string, int, string>();
        foreach (var root in new[] { "array", "list" })
        {
            foreach (var length in new[] { 0, 1, 5 })
            {
                foreach (var terminal in Terminals)
                {
                    data.Add(root, length, terminal);
                }
            }
        }

        return data;
    }

    public static TheoryData<string, string, int, bool> TypedCases()
    {
        var data = new TheoryData<string, string, int, bool>();
        foreach (var domain in new[] { "int", "string", "Box", "int?", "Tracked" })
        {
            foreach (var root in new[] { "array", "list" })
            {
                foreach (var length in new[] { 0, 3 })
                {
                    data.Add(domain, root, length, true);
                    data.Add(domain, root, length, false);
                }
            }
        }

        return data;
    }

    public static TheoryData<string, bool> GenericCases()
    {
        var data = new TheoryData<string, bool>();
        foreach (var terminal in Terminals)
        {
            data.Add(terminal, true);
            data.Add(terminal, false);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ClosedCases))]
    public void ClosedChainPrintsWhatSystemLinqPrintsWithTheSameLambdaTrace(string root, int length, string terminal)
    {
        var result = Parity.Intercepted(EarlyExitPrograms.Closed(root, length, terminal, nullable: true));

        Assert.Null(result.Failure);
        Assert.Contains("." + terminal + " ", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("array")]
    [InlineData("list")]
    public void LastOverNoElementThrowsTheSystemLinqExceptionWithItsMessage(string root)
    {
        var result = Parity.Intercepted(EarlyExitPrograms.Closed(root, 0, "Last", nullable: true));

        Assert.Contains("! System.InvalidOperationException: ", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("array")]
    [InlineData("list")]
    public void LastOverASourceWithNoPassingElementThrowsTheSystemLinqExceptionWithItsMessage(string root)
    {
        var result = Parity.Intercepted(EarlyExitPrograms.Closed(root, 5, "Last", nullable: true));

        var line = result.Output.Split('\n').First(text => text.StartsWith("a.WN.Last ", StringComparison.Ordinal));
        Assert.Contains("! System.InvalidOperationException: ", line, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(TypedCases))]
    public void ElementKindsAndNullableConsumersCompileWithoutWarningsAndPrintWhatSystemLinqPrints(
        string domain,
        string root,
        int length,
        bool nullable)
    {
        var result = Parity.Intercepted(EarlyExitPrograms.Typed(domain, root, length, nullable, Terminals));

        Assert.Null(result.Failure);
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [MemberData(nameof(GenericCases))]
    public void GenericSitesPrintWhatSystemLinqPrintsForEveryElementKindAndBothRoots(string terminal, bool nullable)
    {
        var result = Parity.Intercepted(EarlyExitPrograms.Generic(terminal, nullable));

        Assert.Null(result.Failure);
        Assert.Contains("a.", result.Output, StringComparison.Ordinal);
        Assert.Contains("l.", result.Output, StringComparison.Ordinal);
    }
}
