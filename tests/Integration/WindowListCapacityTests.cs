using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// ToList of a window over a bare root has System.Linq's Capacity: four for one to three elements.
public sealed class WindowListCapacityTests
{
    private const int Windows = 6;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        for (var length = 0; length <= 6; length++)
        {
            int[] array = [.. Enumerable.Range(0, length)];
            var list = new List<int>(array);
            foreach (var count in new[] { -1, 0, 1, 2, 5, int.MaxValue })
            {
                Show(array.Skip(count).ToList());
                Show(array.Take(count).ToList());
                Show(array.Take(count).Skip(1).ToList());
                Show(list.Skip(count).ToList());
                Show(list.Take(count).ToList());
                Show(list.Skip(1).Take(count).ToList());
            }
        }

        static void Show(List<int> made) =>
            Console.WriteLine(made.Capacity + " " + string.Join(",", made));
        """;

    [Fact]
    public void AToListOfEveryBareWindowHasTheCapacityOfSystemLinq()
    {
        var run = Harness.Report(Program);

        Parity.AssertIntercepted(Harness.Classic(Program), run.Result);
        Assert.Equal(Windows, run.Report.Count(entry => entry.Id == ReportDescriptors.InterceptedId));
    }
}
