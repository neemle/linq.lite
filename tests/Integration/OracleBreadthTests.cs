using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleBreadthTests
{
    private static readonly OracleProgram Program = DefaultOracle.Program;

    private static readonly string[] Terminals =
        [
            "Count", "Sum", "ToList", "CountPredicate", "AnyPredicate", "AllPredicate", "Any", "First",
            "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate", "FirstOrDefaultPredicate", "LastPredicate",
            "LastOrDefaultPredicate", "Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate",
            "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "Min", "Max", "Aggregate", "AggregateSeed",
            "AggregateSelector",
        ];

    private static string Method(string terminal) =>
        terminal.StartsWith("Aggregate", StringComparison.Ordinal)
            ? "Aggregate"
            : terminal.Replace("Predicate", string.Empty, StringComparison.Ordinal);

    private static readonly string[] Delegating = ["Where", "Select"];

    private static readonly string[] Indexing = ["WhereIndexed", "SelectIndexed"];

    private static readonly string[] Counted = ["Skip", "Take"];

    private static readonly string[] Wrapping = ["Append", "Prepend"];

    private static IEnumerable<string> Sequences(int length, string[] operators)
    {
        IEnumerable<string> sequences = [string.Empty];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix =>
                operators.Select(op => prefix.Length == 0 ? op : prefix + "." + op)).ToList();
        }

        return sequences;
    }

    private static IEnumerable<string> Chains(int length) => Chains(length, Delegating);

    private static IEnumerable<string> Chains(int length, string[] operators) =>
        Sequences(length, operators)
            .SelectMany(sequence => Terminals.Select(terminal => sequence + "." + terminal));

    // The chains of three links that hold a count operator and, beside it, the named delegate operator.
    private static IEnumerable<string> Mixed(string delegating) =>
        Sequences(3, [delegating, .. Counted])
            .Where(sequence => sequence.Split('.').Contains(delegating)
                && sequence.Split('.').Any(Counted.Contains));

    private static IEnumerable<string> Called(IEnumerable<string> sequences) =>
        sequences.SelectMany(sequence => Terminals.Select(terminal => sequence + "." + Method(terminal)));

    // A count and a wrapper have no Where edge yet.
    private static bool HasCountOrWrapperBeforeWhere(string chain) => chain.Split('.')
        .TakeWhile(link => link != "Where")
        .Any(link => Counted.Contains(link) || Wrapping.Contains(link));

    // A branch names a link by its method, so an index form reads there as Where or Select and the text of a branch
    // cannot say which form it is about: each refusal at a Where link is judged on the shape that makes it. A chain
    // without an index form has its count or wrapper before its first Where, one with it before the refused link.
    private static bool IsRefusedForACountOrWrapper(Shape shape, Site site) =>
        shape.Operators.Any(OperatorTraits.Indexed)
            ? shape.Operators.Take(shape.Fold.FailingLink)
                .Any(op => Counted.Contains(op.ToString()) || Wrapping.Contains(op.ToString()))
            : HasCountOrWrapperBeforeWhere(site.Text);

    // A count after a Where is held over the where classes only, so none when a count already stands under the Where.
    private static bool HasCountAroundWhere(string chain) => chain.Split('.')
        .SkipWhile(link => !Counted.Contains(link))
        .SkipWhile(link => link != "Where")
        .Any(Counted.Contains);

    private static readonly string[] HeldByTheTable =
    [
        "Where.Select.Select.ToList", "Where.Select.Where.ToList", "Select.Where.Where.ToList",
        "Select.Skip.Select.ToList", "Select.Skip.Skip.ToList", "Select.Skip.Take.ToList",
        "Select.Where.Select.ToList", "Select.Where.Select.Count", "Select.Where.Select.Sum",
        "Select.Where.Select.Select.ToList", "Select.Where.Select.Where.ToList", "Select.Where.Select.CountPredicate",
        "Select.Where.Select.AnyPredicate", "Select.Where.Select.AllPredicate", "Select.Where.Select.Any",
        "Select.Where.Select.First", "Select.Where.Select.FirstOrDefault", "Select.Where.Select.Last",
        "Select.Where.Select.LastOrDefault", "Select.Where.Select.FirstPredicate",
        "Select.Where.Select.FirstOrDefaultPredicate", "Select.Where.Select.LastPredicate",
        "Select.Where.Select.LastOrDefaultPredicate", "Select.Where.Select.Single",
        "Select.Where.Select.SingleOrDefault", "Select.Where.Select.SinglePredicate",
        "Select.Where.Select.SingleOrDefaultPredicate", "Select.Where.Select.ElementAt",
        "Select.Where.Select.ElementAtOrDefault", "Select.Where.Select.Contains", "Select.Where.Select.ToArray",
        "Select.Where.Select.Min", "Select.Where.Select.Max", "Select.Where.Select.Aggregate",
        "Select.Where.Select.AggregateSeed", "Select.Where.Select.AggregateSelector",
        "Skip.Where.Where.ToList",
        .. Terminals.Select(terminal => "Skip.Where.Select." + terminal),
        .. Terminals.Select(terminal => "Select.Skip.Where." + terminal),
        "Where.Skip.Skip.ToList", "Where.Skip.Take.ToList", "Where.Take.Skip.ToList", "Where.Take.Take.ToList",
        "Where.Take.Where.ToList",
        .. Terminals.Select(terminal => "Where.Skip.Where." + terminal),
        .. Terminals.Select(terminal => "Where.Select.Skip." + terminal),
        .. Terminals.Select(terminal => "Where.Select.Take." + terminal),
        "Where.Select.WhereIndexed.ToList", "Where.Select.SelectIndexed.ToList", "Select.Where.WhereIndexed.ToList",
        "Select.Where.SelectIndexed.ToList", "Select.Where.Select.WhereIndexed.ToList",
        "Select.Where.Select.SelectIndexed.ToList",
    ];

    private static IEnumerable<string> ShapesOf(string family) => OracleRowIds.In(Program.Source)
        .Where(id => id.StartsWith(family + ".", StringComparison.Ordinal))
        .Select(id => string.Join('.', id.Split('.').Skip(2).SkipLast(1)))
        .Distinct();

    private static int Count(string line) => int.Parse(line.Split(' ')[^1], CultureInfo.InvariantCulture);

    [Fact]
    public void TheModeLinesNameTheFamilyAllOfItsShapesAndWhetherItIsExhaustiveOrAFixedSet()
    {
        var table = ChainWalk.TableShapes();
        var three = OracleSpaces.Length(3, table).Count;
        var four = OracleSpaces.Length(4, table).Count;
        var spanCalls = Enum.GetNames<TerminalKind>().Count(SpanCalls.TakesOverOnAnArray);
        var bare = 2 * (Enum.GetValues<TerminalKind>().Length - 1) - 1 - spanCalls;
        Assert.Contains("mode: Length3 all " + three + " of " + three + " (exhaustive)", Program.Modes);
        Assert.Contains("mode: Length4 all " + four + " of " + four + " (exhaustive)", Program.Modes);
        Assert.Contains("mode: Bare all " + bare + " of " + bare + " (fixed set)", Program.Modes);
        Assert.DoesNotContain(Program.Modes, line => line.Contains("sample", StringComparison.Ordinal));
        Assert.DoesNotContain(Program.Modes, line => line.Contains("seed", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLengthThreeFamilyHoldsEveryChainOfThreeOperatorsExceptTheOnesTheTableAlreadyHolds()
    {
        var shapes = ShapesOf("Length3").ToList();

        var held = HeldByTheTable.Where(chain => chain.Split('.').Length == 4).ToList();
        var chains = Chains(3, [.. Delegating, .. Indexing, .. Counted, .. Wrapping]).ToList();
        var table = ChainWalk.TableShapes()
            .Select(shape => string.Join('.', shape.Operators) + "." + shape.Terminal)
            .ToHashSet();
        Assert.Equal(chains.Count - held.Count, shapes.Count);
        Assert.All(held, chain => Assert.Contains(chain, table));
        Assert.All(held, chain => Assert.DoesNotContain(chain, shapes));
        Assert.All(chains.Where(chain => !held.Contains(chain)), chain => Assert.Contains(chain, shapes));
    }

    [Fact]
    public void TheLengthFourFamilyHoldsEveryChainOfFourOperatorsExceptTheOnesTheTableAlreadyHolds()
    {
        var shapes = ShapesOf("Length4").ToList();

        var held = HeldByTheTable.Where(chain => chain.Split('.').Length == 5).ToList();
        var chains = Chains(4, [.. Delegating, .. Indexing]).ToList();
        Assert.Equal(chains.Count - held.Count, shapes.Count);
        Assert.All(held, chain => Assert.DoesNotContain(chain, shapes));
        Assert.All(chains.Where(chain => !held.Contains(chain)), chain => Assert.Contains(chain, shapes));
    }

    // The report names an index overload as its method, so a refusal line cannot say which form it refused: what
    // Where and Select alone are refused for is read from the sites of the chains that hold no index form.
    private static List<Site> RefusedWithoutAnIndex() =>
    [
        .. OracleSet.Default.Chains().Select(chain => chain.Shape).DistinctBy(shape => shape.Key)
            .Where(shape => !shape.Operators.Any(OperatorTraits.Indexed))
            .SelectMany(shape => shape.Sites)
            .Where(site => !site.Accepted),
    ];

    [Fact]
    public void NoChainOfWhereAndSelectIsExpectedRefusedAnyMore()
    {
        var sites = RefusedWithoutAnIndex();
        var refused = sites.Select(site => site.Text).ToHashSet();

        Assert.All(Chains(3).Concat(Chains(4)).Concat(Chains(5)), chain => Assert.DoesNotContain(chain, refused));
        Assert.All(
            sites.Where(site => site.Link == "Where"),
            site => Assert.True(HasCountOrWrapperBeforeWhere(site.Text), site.Text));
        Assert.All(Called(Mixed("Where")), chain => Assert.Equal(HasCountAroundWhere(chain), refused.Contains(chain)));
        Assert.All(Called(Mixed("Select")), chain => Assert.DoesNotContain(chain, refused));
    }

    [Fact]
    public void ABareTerminalOverAnArrayOrAListIsExpectedRefusedAtItsOwnLinkWithTheTableReason()
    {
        foreach (var terminal in Terminals.Where(terminal => terminal != "Contains"))
        {
            var listOnly = terminal == "ToArray" || SpanCalls.TakesOverOnAnArray(terminal);
            var chains = (listOnly ? 1 : 2) * Terminals.Count(other => Method(other) == Method(terminal));
            var line = "LinkOutsideUnitTable " + Method(terminal) + " " + Method(terminal) + " " + chains;
            Assert.Contains(line, Program.Refusals);
            Assert.Equal(RefusalReason.LinkOutsideUnitTable,
                UnitTable.Fold(RootKind.List, [], Enum.Parse<TerminalKind>(terminal)).Refusal);
        }
    }

    [Fact]
    public void TheSplitAddsUpToTheChainsAndTheRefusalLinesAddUpToTheRefused()
    {
        Assert.Equal(Program.Chains, Program.Intercepted + Program.Refused);
        Assert.Equal(Program.Refused, Program.Refusals.Sum(Count));
        Assert.True(Program.Intercepted > 0);
        Assert.True(Program.Refused > 0);
    }

    [Fact]
    public void ADroppedCorpusEntryUncoversTheShapesOfEveryFamilyOverThatSource()
    {
        var uncovered = Coverage.Uncovered(["n0"]);

        Assert.Contains("Length4 chain Where.Select.Select.Select.Count of the Array root over Empty", uncovered);
        Assert.Contains("Length3 chain Select.Select.Select.Sum of the List root over Empty", uncovered);
        Assert.Contains(
            "Length5 chain Where.Where.Select.Select.Select.Count of the Array root over Empty",
            uncovered);
    }

    [Fact]
    public void TheRequiredBranchesNameTheRefusalOfEveryBareTerminalAndNoneOfAnyChainOfWhereAndSelect()
    {
        var required = Coverage.Required();
        var atWhere = OracleSet.Default.Families.SelectMany(selection => selection.Shapes)
            .SelectMany(shape => shape.Sites.Where(site => site.Link == "Where").Select(site => (shape, site)))
            .ToList();

        Assert.NotEmpty(atWhere);
        Assert.All(atWhere, pair => Assert.True(IsRefusedForACountOrWrapper(pair.shape, pair.site), pair.shape.Key));
        Assert.Equal(
            atWhere.Select(pair => Branches.Refused(pair.site)).Distinct().Order(StringComparer.Ordinal),
            required.Where(branch => branch.StartsWith("refused chain ", StringComparison.Ordinal)
                && branch.EndsWith("at link Where", StringComparison.Ordinal)));
        Assert.Contains("refused chain Sum of the Array root: LinkOutsideUnitTable at link Sum", required);
        Assert.Contains("null argument of Select at link 3 of a chain over the List root", required);
    }

    // Provenance: item LINQ-244, rule 803 pass FULL, round 2 (finding T3F4).
    [Fact]
    public void LengthThreeModeAgreesWithTheIndependentSpaceCount()
    {
        var expected = OracleSpaces.Length(3, ChainWalk.TableShapes()).Count;
        var actual = Program.Modes.Single(line =>
            line.StartsWith("mode: Length3 ", StringComparison.Ordinal));

        Assert.Equal(
            $"mode: Length3 all {expected} of {expected} (exhaustive)",
            actual);
    }

    [Fact]
    public void TheGeneratorTurnsRedWhenNoCorpusEntryReachesTheManyElementShapesTheFamiliesAdded()
    {
        using var output = new StringWriter();

        var code = Cli.Run(
            [Path.Join(Path.GetTempPath(), "linqlite-never-written.cs")],
            output,
            ["n2", "n5", "repeated"]);

        Assert.Equal(1, code);
        Assert.Matches(
            @"coverage: uncovered Length4 chain [A-Za-z.]+ of the (Array|List) root over Many",
            output.ToString());
    }
}
