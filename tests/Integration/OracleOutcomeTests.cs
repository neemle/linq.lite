using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleOutcomeTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private const string OutOfRange = "!System.ArgumentOutOfRangeException(index)";

    private const string OutOfSlice = "!System.ArgumentOutOfRangeException";

    private static readonly string[] Reentrant = ["Recursive", "Configuring"];

    private static readonly string[] CountLinks = ["Skip", "Take", "TakeRange"];

    private static readonly string[] ItemLinks = ["Append", "Prepend"];

    private const string NullSecond = "!System.ArgumentNullException(second)";

    private const string OutOfCount = "!System.ArgumentOutOfRangeException(count)";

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
        bool Swept,
        bool Counted,
        string First);

    private static bool Adds(string link) =>
        ItemLinks.Contains(link) || link.StartsWith("Concat", StringComparison.Ordinal);

    private static bool Concatenates(Row row) => row.Id.Contains(".Concat", StringComparison.Ordinal);

    private static IEnumerable<Row> Rows() => OracleRecords.Off
        .Where(pair => pair.Key.Split('.')[1] is "Array" or "List")
        .Where(pair => !pair.Key.StartsWith("DeepSkips.", StringComparison.Ordinal)
            && !pair.Key.StartsWith("WrapperRefusals.", StringComparison.Ordinal))
        .Select(pair => Parse(pair.Key, pair.Value));

    private static Row Parse(string id, string record)
    {
        var parts = id.Split('.');
        var outer = parts.Skip(2).SkipWhile(ElementTypes).SkipLast(1).TakeWhile(part => part != "around").ToArray();
        var fields = record.Split('\t');
        var rounds = parts[0] is "Twice" or "Recursive" or "Configuring" ? 2 : 1;
        var operators = Delegating(outer.SkipLast(1));
        var inner = Delegating(parts.SkipWhile(part => part != "around"));
        var counted = outer.Any(CountLinks.Contains);
        var swept = counted || outer.Any(Adds) || SweptByArgument(parts[0], outer[^1]);
        var segments = fields[1].Split('|').Take(swept ? int.MaxValue : rounds).ToArray();
        var calls = swept ? string.Join(' ', fields[2].Split(' ').Where(call => call != "#")) : fields[2];
        return new Row(
            parts[0], parts[^1], outer[^1], operators, segments, calls, id, inner, swept, counted, outer[0]);
    }

    // A typed id writes its element types, as in Box-Box, ahead of its links, and none of them is a link.
    private static bool ElementTypes(string part) =>
        part.Split('-').All(name => Domain.Cycle.Any(domain => domain.Name == name));

    private static string[] Delegating(IEnumerable<string> parts) =>
    [
        .. parts.Select(part => part.Replace("Indexed", string.Empty, StringComparison.Ordinal))
            .Where(part => part is "Where" or "Select"),
    ];

    private static bool Indexed(Row row) => row.Id.Contains("Indexed.", StringComparison.Ordinal);

    // One round runs a swept terminal once per argument; a reentrant or nested family does not sweep it.
    private static bool SweptByArgument(string family, string terminal) =>
        SweptKinds.Contains(terminal) && family is not ("Twice" or "Recursive" or "Configuring" or "Nested");

    private static string Expected(Row row, string name) => name switch
    {
        "nullSource" => row.First == "SequenceEqual" || row.First.StartsWith("Concat", StringComparison.Ordinal)
            ? "!System.ArgumentNullException(first)"
            : "!System.ArgumentNullException(source)",
        "nullPredicate" when row.Operators.Contains("Where") => "!System.ArgumentNullException(predicate)",
        "nullSelector" when row.Operators.Contains("Select") => "!System.ArgumentNullException(selector)",
        "nullTerminal" => NullTerminal(row),
        "nullResult" => NullResult(row),
        _ => string.Empty,
    };

    private static string NullResult(Row row) => row.Terminal switch
    {
        "AggregateSelector" => "!System.ArgumentNullException(resultSelector)",
        "ToDictionaryElements" => "!System.ArgumentNullException(elementSelector)",
        _ => string.Empty,
    };

    private static string NullTerminal(Row row) =>
        TakesPredicate(row) ? "!System.ArgumentNullException(predicate)"
        : Folds(row) ? "!System.ArgumentNullException(func)"
        : Keys(row) ? "!System.ArgumentNullException(keySelector)"
        : row.Terminal == "SequenceEqual" ? NullSecond
        : string.Empty;

    private static bool TakesPredicate(Row row) => row.Terminal.EndsWith("Predicate", StringComparison.Ordinal);

    private static bool Folds(Row row) => row.Terminal.StartsWith("Aggregate", StringComparison.Ordinal);

    private static bool Keys(Row row) => row.Terminal.StartsWith("ToDictionary", StringComparison.Ordinal);

    private static bool TakesLambda(Row row) => TakesPredicate(row) || Folds(row) || Keys(row);

    [Fact]
    public void ANullSourceANullPredicateAndANullSelectorFailWithTheArgumentOfTheirLinkOnEveryRowOfEveryFamily()
    {
        var rows = Rows().Where(row => Expected(row, row.Entry).Length > 0).ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            var refused = OracleSweeps.RefusesACount(row.Id, row.Segments.Length);
            Assert.All(
                row.Segments.Select((segment, run) => (segment, run))
                    .Where(pair => !(Concatenates(row) && pair.segment == NullSecond)),
                pair => Assert.Equal(refused[pair.run] ? OutOfCount : Expected(row, row.Entry), pair.segment));
        });
        var quiet = rows.Where(row => !Reentrant.Contains(row.Family) || row.Entry == "nullSource");
        Assert.All(quiet, row => Assert.Equal(string.Empty, row.Calls));
    }

    [Fact]
    public void ANullArgumentThatTheShapeDoesNotHoldAndTheFourPlainEntriesNeverFail()
    {
        var plain = new[] { "n0", "n1", "n2", "n5" };
        var rows = Rows().Where(row => Expected(row, row.Entry).Length == 0
            && (plain.Contains(row.Entry) || row.Entry.StartsWith("null", StringComparison.Ordinal)));

        Assert.All(rows, row =>
        {
            var refused = OracleSweeps.RefusesACount(row.Id, row.Segments.Length);
            Assert.All(row.Segments.Select((segment, run) => (segment, run)), pair => Assert.True(
                refused[pair.run] ? pair.segment == OutOfCount
                    : !Fails(row, pair.segment) || SlicesPastTheEnd(row, pair.segment, pair.run),
                row.Id));
        });
    }

    // System.Linq's own failure on .NET 10, read in its record: ToArray copies a list slice that a Skip has taken past
    // the end, under an Append or Prepend or as the first of a Concat, as in new[] { 3 }.Skip(2).Append(11).ToArray().
    private static bool SlicesPastTheEnd(Row row, string segment, int run) =>
        segment == OutOfSlice && row.Terminal == "ToArray"
        && OracleSweeps.CopiesPastTheEnd(row.Id, row.Segments.Length)[run];

    private static bool Fails(Row row, string segment) =>
        segment.StartsWith('!')
        && !(segment == Invalid && (MayFindNothing.Contains(row.Terminal) || MayFindTwo(row)))
        && !(segment == OutOfRange && row.Terminal == "ElementAt")
        && !(segment == "!System.ArgumentException" && Keys(row))
        && !(segment == NullSecond && Concatenates(row));

    private static bool MayFindNone(Row row) =>
        row.Terminal != "First" && MayFindNothing.Contains(row.Terminal);

    // An Append, a Prepend or a Concat adds elements, so an empty or one-element source can hold two.
    private static bool MayFindTwo(Row row) => Singles.Contains(row.Terminal)
        && (row.Entry is not ("n0" or "n1") || row.Id.Contains("pend.", StringComparison.Ordinal)
            || Concatenates(row));

    [Fact]
    public void AThrowRowThrowsWhereTheArmedValueReachesTheFirstLambdaAndNeverInAShapeWithoutThatOperator()
    {
        var rows = Rows().Where(row => row.Entry is "throwPredicate" or "throwSelector" && !Indexed(row)).ToList();

        foreach (var row in rows)
        {
            AssertThrowRow(row);
        }
    }

    private static void AssertThrowRow(Row row)
    {
        var operatorName = row.Entry == "throwPredicate" ? "Where" : "Select";
        var bare = row.Operators.Length == 0 && row.Entry == "throwPredicate" && TakesPredicate(row);
        if (row.Counted)
        {
            AssertCountedThrowRow(row, operatorName);
            return;
        }

        var early = EarlyExits.Contains(row.Terminal);
        var refused = OracleSweeps.RefusesACount(row.Id, row.Segments.Length);
        Assert.All(row.Segments.Where((_, run) => refused[run]), segment => Assert.Equal(OutOfCount, segment));
        var built = row with { Segments = [.. row.Segments.Where((_, run) => !refused[run])] };
        var unrun = Unrun(row, operatorName).Where((_, run) => !refused[run]).ToList();
        Assert.True(
            early || ThrowsOnlyWhereArmed(row, operatorName) || Threw(built, unrun, operatorName, bare),
            row.Id);
        AssertQuietLater(row);
        Assert.True(Held(row, operatorName) || MayFindTwo(row) || ThrowsAtTheTerminalAlone(row), row.Id);
    }

    // A count can leave nothing to a lambda or to the terminal, so a counted row is judged run by run.
    private static void AssertCountedThrowRow(Row row, string operatorName)
    {
        if (Held(row, operatorName))
        {
            AssertArmedRuns(row, operatorName);
        }
        else
        {
            AssertAsUnarmed(row);
        }
    }

    // How a call shows the armed number in each domain: int and int?, string, Box, Tracked.
    private static string[] Shown(string number) =>
        ["(" + number + ")", "(\"s" + number + "\")", "(Box" + number + ")", "(Tracked" + number + ")"];

    private static bool GetsArmed(Row row, OracleSweep run, string lambda)
    {
        var values = Shown(OracleSweeps.Entry(row.Entry).Arming.Split(": ")[1]);
        return run.Calls.Split(' ').Any(call => call.StartsWith(lambda, StringComparison.Ordinal)
            && values.Any(value => call.EndsWith(value, StringComparison.Ordinal)));
    }

    // The armed number of a predicate row reaches the terminal's own predicate too, where a Concat puts it behind the
    // Select, as in new[] { 3 }.Select(f).Concat(new[] { 7 }).Last(p). A call of it is tagged with its method.
    private static bool TerminalGetsArmed(Row row, OracleSweep run) =>
        row.Entry == "throwPredicate" && TakesPredicate(row)
        && GetsArmed(row, run, row.Terminal[..^"Predicate".Length]);

    // Without a Where only the terminal can throw: in every run where its predicate gets the armed number, in no other.
    private static bool ThrowsAtTheTerminalAlone(Row row) => row.Entry == "throwPredicate" && TakesPredicate(row)
        ? OracleSweeps.Of(OracleRecords.Off[row.Id])
            .All(run => (run.Outcome == Invalid) == TerminalGetsArmed(row, run))
        : !row.Segments.Contains(Invalid);

    // Every run whose lambda of that operator gets the armed value throws; one does where it is the first.
    private static void AssertArmedRuns(Row row, string operatorName)
    {
        var runs = OracleSweeps.Of(OracleRecords.Off[row.Id]);
        var reaching = runs.Where(run => GetsArmed(row, run, operatorName)).ToList();

        Assert.True(reaching.All(run => run.Outcome == Invalid), row.Id);
        if (EarlyExits.Contains(row.Terminal))
        {
            return;
        }

        if (row.Operators[0] == operatorName)
        {
            AssertReached(row, operatorName, reaching.Count);
        }
        else if (row.Terminal is not ("Min" or "Max" or "Aggregate"))
        {
            Assert.True(runs.All(run => run.Outcome != Invalid), row.Id);
        }
    }

    // A first operator meets the armed value in some run, unless every run of the Count runs no selector at all.
    private static void AssertReached(Row row, string operatorName, int reaching)
    {
        var unrun = Unrun(row, operatorName);
        var runs = OracleSweeps.Of(OracleRecords.Off[row.Id]);

        var called = runs.Select(run => run.Calls.Contains(operatorName, StringComparison.Ordinal));
        Assert.True(called.Zip(unrun).All(run => !(run.First && run.Second)), row.Id);
        Assert.True(
            reaching > 0 || (unrun.Count > 0 && unrun.All(skipped => skipped))
                || StoppedAtADifference(row, runs.Select(run => run.Outcome)),
            row.Id);
    }

    // SequenceEqual answers false at the first element that differs from its second sequence, maybe before
    // the armed one.
    private static bool StoppedAtADifference(Row row, IEnumerable<string> outcomes) =>
        row.Terminal == "SequenceEqual" && outcomes.All(outcome => outcome == "false");

    // So does SequenceEqual in some runs only, and ToDictionary at a repeated key: such a row throws in exactly the
    // runs whose lambda got the armed value.
    private static bool ThrowsOnlyWhereArmed(Row row, string operatorName) =>
        (row.Terminal == "SequenceEqual" || Keys(row))
        && OracleSweeps.Of(OracleRecords.Off[row.Id])
            .All(run => (run.Outcome == Invalid) == GetsArmed(row, run, operatorName));

    // A Count over a Concat asks its first sequence cheaply, so a Select there does not run: new[] { 1 }.Select(f)
    // .Concat(new List<int>()).Count() calls no f. Only a selector row can lose its throw that way.
    private static IReadOnlyList<bool> Unrun(Row row, string operatorName) => operatorName == "Select"
        ? OracleSweeps.CountsWithoutSelectors(row.Id, row.Segments.Length)
        : [];

    // Where some runs count without the selector, a run throws exactly where it does not.
    private static bool Threw(Row row, IReadOnlyList<bool> unrun, string operatorName, bool bare) =>
        unrun.Contains(true)
            ? row.Segments.Select(segment => segment != Invalid).SequenceEqual(unrun)
            : Thrown(row, operatorName, bare);

    // Arming a lambda that the shape does not have changes nothing: each run is the run of n5 with its counts, unless
    // the terminal's predicate gets the armed number there, and that run throws.
    private static void AssertAsUnarmed(Row row)
    {
        var plain = row.Id[..^row.Entry.Length] + "n5";
        var counts = OracleSweeps.Tuples(row.Id).Select(tuple => string.Join(',', tuple)).ToList();
        var all = OracleSweeps.Tuples(plain).Select(tuple => string.Join(',', tuple)).ToList();
        var runs = OracleSweeps.Of(OracleRecords.Off[row.Id]);
        var unarmed = OracleSweeps.Of(OracleRecords.Off[plain]);
        var each = runs.Count / counts.Count;
        var expected = counts.SelectMany(tuple => unarmed.Skip(all.IndexOf(tuple) * each).Take(each))
            .Select((run, at) => at < runs.Count && TerminalGetsArmed(row, runs[at])
                ? runs[at] with { Outcome = Invalid }
                : run);

        Assert.Equal(expected, runs);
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
            if (first && TakesLambda(row) && row.Operators.All(op => op == "Select"))
            {
                AssertTerminalThrows(row);
            }
        }

        Assert.All(rows.Where(Plain), row => Assert.DoesNotContain(Invalid, row.Segments));
    }

    // The armed terminal call throws in every run that has the elements for it; unseeded folds need one more.
    private static void AssertTerminalThrows(Row row)
    {
        if (!row.Counted)
        {
            Assert.True(row.Segments[0] == Invalid, row.Id);
            return;
        }

        var needed = (row.Entry == "throwTerminal" ? 1 : 2) + (row.Terminal == "Aggregate" ? 1 : 0);
        var left = OracleSweeps.Left(row.Id, row.Segments.Length);

        Assert.True(left.Any(elements => elements >= needed), row.Id);
        Assert.True(row.Segments.Zip(left).All(run => run.Second < needed || run.First == Invalid), row.Id);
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
