using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

// Every terminal a wrapper answers has a scenario of its own in the demo, for each wrapper over each root.
public sealed class DemoCoversWrappersTests
{
    [Theory]
    [InlineData(OperatorKind.Append)]
    [InlineData(OperatorKind.Prepend)]
    [InlineData(OperatorKind.Concat)]
    public void EveryAnsweredTerminalHasAScenarioOverBothRoots(OperatorKind wrapper)
    {
        var names = InstrManifests.RealNames().ToHashSet(StringComparer.Ordinal);

        var expected =
            from root in CorpusRoots.All
            let state = UnitTable.Start(root).Next(wrapper)!
            from terminal in Enum.GetValues<TerminalKind>()
            where state.Answer(terminal) is not null
            select (root == RootKind.List ? "list-" : string.Empty) + Named(wrapper.ToString()) + "-"
                + Named(terminal.ToString());

        var missing = expected.Except(names, StringComparer.Ordinal).ToList();
        Assert.Empty(missing);
    }

    private static string Named(string kind) => kind is "ToList" or "ToArray"
        ? kind.ToLowerInvariant()
        : string.Concat(kind.Select((letter, at) =>
            (at > 0 && char.IsUpper(letter) ? "-" : string.Empty) + char.ToLowerInvariant(letter)));
}
