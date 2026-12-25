using Xunit;

namespace LinqLite.Integration.Tests;

// An element that is a tuple is walked over another collection type as over an array: foreach names ValueTuple.
public sealed class TupleCollectionWrapperTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var set = new HashSet<(int A, int B)> { (1, 2), (3, 4) };
        var queue = new Queue<(int A, int B)>(set);
        var added = (A: 5, B: 6);
        Console.WriteLine(string.Join(";", set.Append(added).ToList()));
        Console.WriteLine(string.Join(";", set.Prepend(added).ToArray()));
        Console.WriteLine(set.Append(added).Where(x => x.A > 1).Count());
        Console.WriteLine(queue.Append(added).Select(x => x.B).Sum());
        Console.WriteLine(queue.Concat(new[] { added }).Contains(added));

        (int A, int B)[] array = [(1, 2), (3, 4)];
        var list = new List<(int A, int B)>(array);
        IEnumerable<(int A, int B)> sequence = queue;
        Console.WriteLine(string.Join(";", array.Where(x => x.A > 1).Append(added).ToList()));
        Console.WriteLine(array.Concat(sequence).Count());
        Console.WriteLine(string.Join(";", list.Concat(sequence).ToList()));
        """;

    // Another collection type takes one Append, Prepend or Concat, alone: a link behind it stays System.Linq's.
    [Fact]
    public void AWrapperOverTuplesAnswersAsSystemLinq()
    {
        var run = Harness.Report(Program);

        Parity.AssertIntercepted(Harness.Classic(Program), run.Result);

        Assert.Equal(
            [
                "Append.Select.Sum:LinkOutsideUnitTable", "Append.ToList:", "Append.Where.Count:LinkOutsideUnitTable",
                "Concat.Contains:", "Concat.Count:", "Concat.ToList:", "Prepend.ToArray:", "Where.Append.ToList:",
            ],
            ReportReader.Chains(run.Report).Select(entry => entry.Chain + ":" + entry.Reason)
                .Order(StringComparer.Ordinal));
        ReportAgreementTests.AssertAgreement(Program, run);
    }
}
