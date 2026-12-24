using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleOutcomeTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private const string OutOfRange = "!System.ArgumentOutOfRangeException(index)";

    private static readonly string[] Reentrant = ["Recursive", "Configuring"];

    private static readonly string[] EarlyExits =
    [
        "AnyPredicate", "AllPredicate", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate",
        "FirstOrDefaultPredicate", "LastPredicate", "LastOrDefaultPredicate", "Single", "SingleOrDefault",
        "SinglePredicate", "SingleOrDefaultPredicate", "ElementAt", "ElementAtOrDefault", "Contains",
    ];

    private static readonly string[] SweptKinds =
        ["ElementAt", "ElementAtOrDefault", "Contains", "AggregateSeed", "AggregateSelector"];

    private static readonly string[] NoElementThrowers =
        ["First", "Last", "FirstPredicate", "LastPredicate", "Single", "SinglePredicate"];

    private static readonly string[] MayFindNothing = [.. NoElementThrowers, "Min", "Max", "Aggregate"];

    private static readonly string[] Singles =
        ["Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate"];

    private static readonly string[] TerminalThrowFamilies = ["Length3", "Length4", "Length5", "Bare"];

    private static readonly string[] Overflow = ["overflow", "overflowSelect", "overflowTail", "overflowSelectTail"];

    private sealed record Row(
        string Family,
        string Entry,
        string Terminal,
        string[] Operators,
        string[] Segments,
        string Calls,
        string Id,
        string[] Inner,
        bool Swept = false);

    private static IEnumerable<Row> Rows() => OracleRecords.Off
        .Where(pair => pair.Key.Split('.')[1] is "Array" or "List")
        .Where(pair => !pair.Key.StartsWith("CountRefusals.", StringComparison.Ordinal)
            && !pair.Key.StartsWith("WrapperRefusals.", StringComparison.Ordinal))
        .Select(pair => Parse(pair.Key, pair.Value));

    private static Row Parse(string id, string record)
    {
        var parts = id.Split('.');
        var outer = parts.Skip(2).SkipLast(1).TakeWhile(part => part != "around").ToArray();
        var fields = record.Split('\t');
        var rounds = parts[0] is "Twice" or "Recursive" or "Configuring" ? 2 : 1;
        var operators = outer.SkipLast(1).Where(part => part is "Where" or "Select").ToArray();
        var inner = parts.SkipWhile(part => part != "around").Where(part => part is "Where" or "Select").ToArray();
        var swept = SweptKinds.Contains(outer[^1]) && rounds == 1 && parts[0] != "Nested";
        var segments = fields[1].Split('|').Take(swept ? int.MaxValue : rounds).ToArray();
        var calls = swept ? string.Join(' ', fields[2].Split(' ').Where(call => call != "#")) : fields[2];
        return new Row(parts[0], parts[^1], outer[^1], operators, segments, calls, id, inner, swept);
    }

    private static string Expected(Row row, string name) => name switch
    {
        "nullSource" => "!System.ArgumentNullException(source)",
        "nullPredicate" when row.Operators.Contains("Where") => "!System.ArgumentNullException(predicate)",
        "nullSelector" when row.Operators.Contains("Select") => "!System.ArgumentNullException(selector)",
        "nullTerminal" => NullTerminal(row),
        "nullResult" when row.Terminal == "AggregateSelector" => "!System.ArgumentNullException(resultSelector)",
        _ => string.Empty,
    };

    private static string NullTerminal(Row row) =>
        TakesPredicate(row) ? "!System.ArgumentNullException(predicate)"
        : Folds(row) ? "!System.ArgumentNullException(func)"
        : string.Empty;

    private static bool TakesPredicate(Row row) => row.Terminal.EndsWith("Predicate", StringComparison.Ordinal);

    private static bool Folds(Row row) => row.Terminal.StartsWith("Aggregate", StringComparison.Ordinal);

    private static bool TakesLambda(Row row) => TakesPredicate(row) || Folds(row);

    [Fact]
    public void ANullSourceANullPredicateAndANullSelectorFailWithTheArgumentOfTheirLinkOnEveryRowOfEveryFamily()
    {
        var rows = Rows().Where(row => Expected(row, row.Entry).Length > 0).ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.All(row.Segments, segment => Assert.Equal(Expected(row, row.Entry), segment)));
        var quiet = rows.Where(row => !Reentrant.Contains(row.Family) || row.Entry == "nullSource");
        Assert.All(quiet, row => Assert.Equal(string.Empty, row.Calls));
    }

    [Fact]
    public void ANullArgumentThatTheShapeDoesNotHoldAndTheFourPlainEntriesNeverFail()
    {
        var plain = new[] { "n0", "n1", "n2", "n5" };
        var rows = Rows().Where(row => Expected(row, row.Entry).Length == 0
            && (plain.Contains(row.Entry) || row.Entry.StartsWith("null", StringComparison.Ordinal)));

        Assert.All(rows, row => Assert.All(row.Segments, segment => Assert.False(Fails(row, segment))));
    }

    private static bool Fails(Row row, string segment) =>
        segment.StartsWith('!')
        && !(segment == Invalid && (MayFindNothing.Contains(row.Terminal) || MayFindTwo(row)))
        && !(segment == OutOfRange && row.Terminal == "ElementAt");

    private static bool MayFindNone(Row row) =>
        row.Terminal != "First" && MayFindNothing.Contains(row.Terminal);

    // An Append or a Prepend adds an element, so an empty or one-element source can hold two.
    private static bool MayFindTwo(Row row) => Singles.Contains(row.Terminal)
        && (row.Entry is not ("n0" or "n1") || row.Id.Contains("pend.", StringComparison.Ordinal));

    [Fact]
    public void AThrowRowThrowsWhereTheArmedValueReachesTheFirstLambdaAndNeverInAShapeWithoutThatOperator()
    {
        var rows = Rows().Where(row => row.Entry is "throwPredicate" or "throwSelector").ToList();

        foreach (var row in rows)
        {
            AssertThrowRow(row);
        }
    }

    private static void AssertThrowRow(Row row)
    {
        var operatorName = row.Entry == "throwPredicate" ? "Where" : "Select";
        var bare = row.Operators.Length == 0 && row.Entry == "throwPredicate" && TakesPredicate(row);
        var early = EarlyExits.Contains(row.Terminal);
        Assert.True(early || Thrown(row, operatorName, bare), row.Id);
        AssertQuietLater(row);
        Assert.True(Held(row, operatorName) || bare || MayFindTwo(row) || !row.Segments.Contains(Invalid), row.Id);
    }

    private static void AssertQuietLater(Row row)
    {
        if (row.Terminal != "Last" && !row.Swept && !MayFindTwo(row) && !MayFindNone(row))
        {
            Assert.All(row.Segments.Skip(1), segment => Assert.NotEqual(Invalid, segment));
        }
    }

    private static bool Thrown(Row row, string operatorName, bool bare)
    {
        var first = row.Operators.Length > 0 && row.Operators[0] == operatorName;
        var threw = row.Segments[0] == Invalid;
        var empty = row.Terminal is "Min" or "Max" or "Aggregate";
        return (empty ? !first || threw : first == threw) || row.Inner.Contains(operatorName) || bare;
    }

    private static bool Held(Row row, string operatorName) => row.Operators.Concat(row.Inner).Contains(operatorName);

    [Fact]
    public void ATerminalThrowRowAlwaysThrowsWhereEveryElementReachesTheTerminalPredicateAndNeverWithoutOne()
    {
        var rows = Rows().Where(row => row.Entry is "throwTerminal" or "throwTerminalLater").ToList();

        Assert.NotEmpty(rows);
        foreach (var row in rows.Where(row => TerminalThrowFamilies.Contains(row.Family)))
        {
            var first = row.Entry == "throwTerminal" || row.Terminal == "CountPredicate";
            var reached = first && TakesLambda(row) && row.Operators.All(op => op == "Select");
            Assert.True(!reached || row.Segments[0] == Invalid, row.Id);
        }

        Assert.All(rows.Where(Plain), row => Assert.DoesNotContain(Invalid, row.Segments));
    }

    private static bool Plain(Row row) =>
        !TakesLambda(row) && !MayFindNothing.Contains(row.Terminal) && !Singles.Contains(row.Terminal);

    [Fact]
    public void AnOverflowRowOverflowsOnlyInAShapeThatEndsInASum()
    {
        var rows = Rows().Where(row => Overflow.Contains(row.Entry)).ToList();

        Assert.NotEmpty(rows);
        var other = rows.Where(row => row.Terminal != "Sum");
        Assert.All(other, row => Assert.DoesNotContain("!System.OverflowException", row.Segments));
        Assert.Contains(rows, row => row.Terminal == "Sum" && row.Segments[0] == "!System.OverflowException");
    }
}
