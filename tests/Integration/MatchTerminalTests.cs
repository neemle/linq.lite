using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchTerminalTests
{
    private static readonly (string Values, int Target)[] Accepted =
    [
        ("new int[0]", 10),
        ("new[] { 1 }", 10),
        ("new[] { 1, 2 }", 10),
        ("new[] { 3, 3 }", 0),
        ("new[] { 12 }", 10),
        ("new[] { 12, 1, 4 }", 10),
        ("new[] { 1, 12, 4, 5 }", 10),
        ("new[] { 1, 2, 4, 12 }", 10),
        ("new[] { 1, 12, 4, 13, 5 }", 10),
        ("new[] { 12, 13, 1 }", 10),
    ];

    private static readonly int[] Targets = [0, 1, 3, 4, 5];

    [Fact]
    public void ZeroOneAndTwoAcceptedElementsGiveSystemLinqResultsExceptionsAndCalls()
    {
        AssertSameAsSystemLinq(label => string.Concat(Accepted.Select((row, index) =>
            "H.Run(\"" + label + "." + index + "\", " + row.Values + ", " + row.Target + ", @GO@);\n")));
    }

    [Fact]
    public void AListChangedAtAnyCallGivesSystemLinqResultWhereverTheScanEnds()
    {
        AssertSameAsSystemLinq(label => string.Concat(Targets.Select(target =>
            "H.Changed(\"" + label + "." + target + "\", new[] { 1, 2, 4, 5 }, " + target + ", @GO@, "
            + (label.StartsWith("list.", StringComparison.Ordinal)
                ? MatchTerminalPrograms.ListChanges
                : MatchTerminalPrograms.ArrayChanges)
            + ");\n")));
    }

    private static void AssertSameAsSystemLinq(Func<string, string> statements)
    {
        var source = MatchTerminalPrograms.Source(statements);

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(MatchTerminalPrograms.Interceptors, Parity.InterceptorCount(result));
    }
}
