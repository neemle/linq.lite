using LinqLite.Emit;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The generic part of the allocation gate; the closed part reads the image of each oracle leg (command alloc-gate).
public sealed class AllocationGateTests(ITestOutputHelper output)
{
    private static readonly ExceptionList Exceptions = AllocationExceptions.All;

    public static TheoryData<TerminalKind> Terminals => [.. Enum.GetValues<TerminalKind>()];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void GenericCodeAllocatesOnlyWhatANamedExceptionAllows(TerminalKind terminal)
    {
        var reading = GenericScan.Of(terminal);
        output.WriteLine($"{GenericScan.Chains(terminal).Length} generic chains, {reading.Sites.Length} sites read");

        var verdict = AllocationVerdict.Of(reading, Exceptions);
        var unused = Exceptions.Entries
            .Where(entry => entry.Where.Shapes.Any(shape => !shape.Closed))
            .Where(entry => entry.Where.Terminals.Contains(terminal.ToString()))
            .Where(entry => !verdict.Matches.Any(match =>
                match.Entry == entry.Name && match.Cell.Terminal == terminal.ToString()))
            .Select(entry => "\nstale entry '" + entry.Name + "': no generic site for terminal " + terminal)
            .ToList();

        Assert.True(verdict.Clean && unused.Count == 0, verdict.Text + string.Concat(unused));
    }

    [Fact]
    public void EveryGenericShapeAnExceptionNamesHasASiteOfIt()
    {
        var stale =
            from entry in Exceptions.Entries
            from shape in entry.Where.Shapes
            where !shape.Closed && !entry.Where.Terminals.Any(terminal => Matched(entry, terminal, shape))
            select entry.Name + ": " + shape.Text;

        Assert.Empty(stale);
    }

    [Fact]
    public void ExceptionsNameTerminalsAndRootsOfTheGenerator()
    {
        Assert.All(Exceptions.Entries, entry =>
        {
            Assert.Subset(Enum.GetNames<TerminalKind>().ToHashSet(), entry.Where.Terminals.ToHashSet());
            Assert.Subset(
                Enum.GetNames<RootKind>().ToHashSet(), entry.Where.Shapes.Select(shape => shape.Root).ToHashSet());
        });
    }

    [Fact]
    public void ChainsReadFromTwoCompilationsGiveTheSameFindings()
    {
        var chains = GenericScan.Chains(TerminalKind.ToList).Take(GenericScan.Batch).ToList();
        var none = ExceptionList.Of();

        var first = AllocationVerdict.Of(GenericScan.Run(chains), none);
        var second = AllocationVerdict.Of(GenericScan.Run(chains), none);

        Assert.NotEmpty(first.Undecided);
        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void TheCommandReadsTheNamespaceTheEmitterWrites() =>
        Assert.Equal(Emitter.GeneratedNamespace, AllocGateCommand.GeneratedSpace);

    private static bool Matched(AllocationException entry, string terminal, CellShape shape) =>
        AllocationVerdict.Of(GenericScan.Of(Enum.Parse<TerminalKind>(terminal)), Exceptions).Matches
            .Contains(new EntryMatch(entry.Name, new Cell(terminal, shape)));
}
