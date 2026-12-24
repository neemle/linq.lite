using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitStateIdentityTests
{
    private static readonly UnitKind Probe = Enum.GetValues<UnitKind>().Max() + 1;

    private readonly UnitInterner _interner = new();

    private readonly ProbeRule _rule;

    public UnitStateIdentityTests()
    {
        _rule = new ProbeRule(_interner);
    }

    [Fact]
    public void StatesThatDifferInOneParameterAreDistinctAndPrintDistinctNames()
    {
        var one = State(UnitTable.ArrayRoot, 1);
        var two = State(UnitTable.ArrayRoot, 2);

        Assert.NotSame(one, two);
        Assert.Equal(Probe + "(count=1)[ArrayRoot]", one.Name);
        Assert.Equal(Probe + "(count=2)[ArrayRoot]", two.Name);
    }

    [Fact]
    public void EqualKindSourceAndParametersInternToOneState()
    {
        Assert.Same(State(UnitTable.ArrayRoot, 1), State(UnitTable.ArrayRoot, 1));
    }

    [Fact]
    public void StatesThatDifferInTheSourceAreDistinct()
    {
        Assert.NotSame(State(UnitTable.ArrayRoot, 1), State(UnitTable.ListRoot, 1));
    }

    [Fact]
    public void StatesThatDifferInTheKindAreDistinct()
    {
        var other = _interner.Intern(Probe + 1, _rule, UnitTable.ArrayRoot, new UnitParameter("count", 1));

        Assert.NotSame(State(UnitTable.ArrayRoot, 1), other);
    }

    [Fact]
    public void ARuleThatChangesAParameterKeepsTheSource()
    {
        var start = State(UnitTable.ListRoot, 1);

        var next = start.Next(OperatorKind.Where);

        Assert.Same(start.Source, next!.Source);
        Assert.Same(State(UnitTable.ListRoot, 2), next);
    }

    [Fact]
    public void AStateWithNeitherSourceNorParametersIsNamedByItsKind()
    {
        Assert.Equal(Probe.ToString(), _interner.Intern(Probe, _rule, null).Name);
    }

    [Fact]
    public void ParametersArePrintedInTheirDeclaredOrder()
    {
        var state = _interner.Intern(Probe, _rule, null, new UnitParameter("to", 2), new UnitParameter("from", 1));

        Assert.Equal(Probe + "(to=2,from=1)", state.Name);
    }

    [Fact]
    public void TheFlatStatesHaveNoSourceAndNoParametersAndTheirWhereAndSelectEdgesHaveNoOutcome()
    {
        foreach (var state in UnitTable.States)
        {
            Assert.Null(state.Source);
            Assert.Equal(0, state.Parameters.Length);
            Assert.Equal(state.Kind.ToString(), state.Name);
            Assert.All(
                new[] { OperatorKind.Where, OperatorKind.Select }.Select(state.Edge).OfType<UnitEdge>(),
                edge => Assert.Equal((false, false), (edge.MayCollapse, edge.MayKeepSource)));
        }
    }

    [Fact]
    public void StatePathsStopAtTheSourceDepthBound()
    {
        var start = _interner.Intern(Probe, _rule, null);

        var paths = StatePaths.From(start);

        Assert.Equal(StatePaths.SourceDepth, paths.Keys.Max(Depth));
        Assert.Equal(StatePaths.SourceDepth + 1, paths.Count);
    }

    private static int Depth(UnitState state) => state.Source is null ? 0 : 1 + Depth(state.Source);

    private UnitState State(UnitState source, int count) =>
        _interner.Intern(Probe, _rule, source, new UnitParameter("count", count));

    private sealed class ProbeRule(UnitInterner interner) : IUnitRule
    {
        public string? ReferenceClass(UnitState state) => null;

        public UnitEdge? Next(UnitState state, OperatorKind op) => state.Parameters.Length == 0
            ? new UnitEdge(interner.Intern(state.Kind, this, state))
            : new UnitEdge(interner.Intern(state.Kind, this, state.Source, Counted(state.Parameters[0])));

        public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => null;

        private static UnitParameter Counted(UnitParameter count) => count with { Value = count.Value + 1 };
    }
}
