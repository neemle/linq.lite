using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleLinkCoverTests
{
    private static readonly string[] OfEveryTerminal = ["Where", "Select", "Skip", "Take"];

    private static readonly IReadOnlyList<Shape> Table = ChainWalk.TableShapes();

    private static readonly IReadOnlyList<FamilySelection> Families = FamilySelections.All(Table);

    private sealed record Chain(string Root, string[] Links, string Terminal)
    {
        public string Sequence => Root + ":" + string.Join('.', Links);

        public static Chain Of(string key)
        {
            var parts = key[(key.IndexOf(':') + 1)..].Split('.');
            return new Chain(key[..key.IndexOf(':')], parts[..^1], parts[^1]);
        }
    }

    // Every chain of the length, from the written-out space of the tests and an empty table.
    private static List<Chain> Space(int length) => [.. OracleSpaces.Length(length, []).Select(Chain.Of)];

    private static HashSet<string> Written(int length) =>
    [
        .. Families.Single(family => family.Family.ToString() == "Length" + length).Shapes
            .Concat(Table.Where(shape => shape.Operators.Count == length))
            .Select(shape => shape.Key),
    ];

    private static string Key(Chain chain) => chain.Sequence + "." + chain.Terminal;

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EverySequenceOfLinksIsWritten(int length)
    {
        var written = Written(length).Select(key => Chain.Of(key).Sequence).ToHashSet();

        Assert.Subset(written, Space(length).Select(chain => chain.Sequence).ToHashSet());
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ASequenceOfWhereSelectSkipAndTakeTakesEveryTerminal(int length)
    {
        var written = Written(length);

        var plain = Space(length).Where(chain => chain.Links.All(OfEveryTerminal.Contains)).ToList();

        Assert.NotEmpty(plain);
        Assert.Subset(written, plain.Select(Key).ToHashSet());
    }

    [Fact]
    public void ASequenceWithATakeOverARangeTakesEveryTerminalWhateverElseItHolds()
    {
        var ranged = Space(3).Where(chain => chain.Links.Contains(nameof(OperatorKind.TakeRange))).ToList();

        Assert.NotEmpty(ranged);
        Assert.Subset(Written(3), ranged.Select(Key).ToHashSet());
    }

    [Theory]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(5, 3)]
    public void EveryTerminalFollowsEveryRunOfAdjacentLinksWhereverItStands(int length, int run)
    {
        var written = Written(length).Select(Chain.Of).ToList();
        var space = Space(length);

        foreach (var at in Enumerable.Range(0, length - run + 1))
        {
            string Run(Chain chain) =>
                chain.Root + ":" + string.Join('.', chain.Links.Skip(at).Take(run)) + "." + chain.Terminal;

            Assert.Subset(written.Select(Run).ToHashSet(), space.Select(Run).ToHashSet());
        }
    }

    [Fact]
    public void ASequenceThatAddsAnElementTakesCount()
    {
        var written = Written(3);

        var adding = Space(3)
            .Where(chain => chain.Terminal == nameof(TerminalKind.Count)
                && chain.Links.Any(link => link is "Append" or "Prepend" or "ConcatArray" or "ConcatList"))
            .ToList();

        Assert.NotEmpty(adding);
        Assert.Subset(written, adding.Select(Key).ToHashSet());
    }

    [Fact]
    public void ACountLinkAloneTakesEveryTerminalAndInAPairToListAndEveryOneIsIntercepted()
    {
        string[] counting = ["Skip", "Take"];
        var written = Families.SelectMany(family => family.Shapes).Concat(Table).Where(shape => shape.Accepted)
            .Select(shape => shape.Key).ToHashSet();

        var alone = from root in CorpusRoots.All
                    from op in counting
                    from terminal in TerminalForms.Tabled
                    select root + ":" + op + "." + terminal;
        var pairs = from root in CorpusRoots.All
                    from first in OfEveryTerminal
                    from second in OfEveryTerminal
                    where counting.Contains(first) || counting.Contains(second)
                    select root + ":" + first + "." + second + ".ToList";

        Assert.Subset(written, alone.Concat(pairs).ToHashSet());
    }

    [Fact]
    public void TheProgramOfEveryShapeHoldsEveryShapeOfTheCorpus()
    {
        var chains = OracleSet.Default.Chains();

        var compiled = chains.Where(DefaultOracle.InEveryShapeProgram).Select(chain => chain.Shape.Key).ToHashSet();

        Assert.Subset(compiled, chains.Select(chain => chain.Shape.Key).ToHashSet());
    }
}
