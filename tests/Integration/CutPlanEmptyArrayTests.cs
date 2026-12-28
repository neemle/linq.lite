using Xunit;

namespace LinqLite.Integration.Tests;

// A part of a chain is asked over an empty array its own call never refused: no element of it is read unchecked.
public sealed class CutPlanEmptyArrayTests
{
    private const string Seen = "IEnumerable<int> hidden = new int[0];\n";

    private static readonly string[] Asked =
    [
        "none.Select(f).Prepend(7).LastOrDefault(99)",
        "none.Select(f).Prepend(7).Last()",
        "none.Concat(fresh).Select(f).Last()",
        "none.Concat(fresh).Select(f).LastOrDefault(99)",
        "none.Select(f).DefaultIfEmpty().Last()",
    ];

    private static readonly string[] Others =
    [
        "fresh.Select(f).Prepend(7).LastOrDefault()",
        "none.Select(f).Select(f).Prepend(7).Last()",
        "none.Select(f).Prepend(6).Prepend(7).Last()",
        "none.Select(f).Prepend(7).Append(8).Last()",
        "none.Select(f).Append(8).Prepend(7).Last()",
        "none.Select(f).Append(7).Last()",
        "none.Select(f).Prepend(7).First()",
        "none.Select(f).Prepend(7).Any()",
        "none.Select(f).Prepend(7).ElementAt(0)",
        "none.Select(f).Prepend(7).ElementAtOrDefault(1)",
        "none.Select(f).Prepend(7).Contains(7)",
        "none.Select(f).Prepend(7).Count()",
        "none.Select(f).Prepend(7).ToArray()",
        "none.Select(f).Prepend(7).ToList()",
        "none.Select(f).Prepend(7).Skip(0).Last()",
        "none.Select(f).Prepend(7).Skip(1).LastOrDefault(99)",
        "none.Select(f).Prepend(7).Take(1).Last()",
        "none.Select(f).Prepend(7).Take(2).LastOrDefault(99)",
        "none.Select(f).Prepend(7).Take(1).Select(f).Last()",
        "a.Take(0).Select(f).Prepend(7).Last()",
        "none.Skip(1).Select(f).Prepend(7).Last()",
        "none.Where(p).Select(f).Prepend(7).Last()",
        "a.Select(f).Prepend(7).Last()",
        "hidden.Select(f).Prepend(7).LastOrDefault(99)",
        "none.Concat(fresh).Select(f).Prepend(7).Last()",
        "none.Concat(fresh).Select(f).ToArray()",
        "none.Concat(fresh).Where(p).Last()",
        "none.Select(f).Concat(fresh).Last()",
        "none.Select(f).Concat(a).Last()",
        "none.Select(f).Concat(fresh).Prepend(7).Last()",
        "none.Select(f).Prepend(7).Concat(fresh).Last()",
        "none.Select(f).Reverse().First()",
        "none.Select(f).Reverse().FirstOrDefault(9)",
        "none.Select(f).Reverse().Last()",
        "none.Select(f).Union(fresh).Prepend(7).Last()",
        "none.Concat(Enumerable.Repeat(7, 0)).Contains(0)",
        "a.Concat(Enumerable.Repeat(7, 0)).Contains(0)",
        "a.Where(p).Concat(Enumerable.Repeat(7, 0)).Contains(0)",
    ];

    [Fact]
    public void TheLastElementOfAPartOverAnEmptyArrayAnswersAsSystemLinqDoes()
    {
        var program = LaterOperatorPrograms.Wrap(Asked, Seen);
        var run = Harness.Report(program);

        Assert.Equal(
            Asked.Length,
            ReportReader.Chains(run.Report).Count(chain => chain.Outcome == "Intercepted"));
        Parity.AssertIntercepted(Harness.Classic(program), run.Result);
    }

    [Fact]
    public void EveryOtherWayToAPartOverAnEmptyArrayAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(
            LaterOperatorPrograms.Wrap(Others, Seen),
            left:
            [
                "Select.Prepend.LastOrDefault RootTypeNotSupported",
                "Select.Union.Prepend.Last LinkOutsideUnitTable",
            ]);
}
