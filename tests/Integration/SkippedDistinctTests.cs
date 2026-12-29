using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Distinct, a skip, a Select and a second skip: with the first skip left out the last has no unit (LINQ-647).
public sealed class SkippedDistinctTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var a in new int[][] { [3, 1, 4, 1, 5, 9], [3, 1, 4], [3], [] })
        {
            var l = a.ToList();
            Run(() => a.Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
            Run(() => l.Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
            Run(() => a.Where(x => Keep(x)).Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
            Run(() => a.Distinct().Skip(1).Select(x => Map(x)).Skip(1).Take(2).END);
            IList<int> i = a;
            Run(() => i.Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
            Run(() => new HashSet<int>(a).Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
            Run(() => a.Append(7).Distinct().Skip(1).Select(x => Map(x)).Skip(1).END);
        }

        static bool Keep(int x)
        {
            Console.Write("k" + x + " ");
            return x != 4;
        }

        static int Map(int x)
        {
            Console.Write("m" + x + " ");
            return x + 1;
        }

        static void Run(Func<object> chain)
        {
            try
            {
                Console.WriteLine(chain());
            }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name);
            }
        }
        """;

    [Theory]
    [InlineData("First()")]
    [InlineData("FirstOrDefault()")]
    [InlineData("Any()")]
    [InlineData("ElementAt(0)")]
    [InlineData("ElementAtOrDefault(1)")]
    [InlineData("Count()")]
    [InlineData("Sum()")]
    [InlineData("Last()")]
    [InlineData("ToArray().Length")]
    [InlineData("ToHashSet().Count")]
    [InlineData("ToDictionary(x => x).Count")]
    public void TheChainIsGeneratedOrRefusedWithAReasonAndAnswersAsSystemLinq(string end)
    {
        var program = Program.Replace("END", end, StringComparison.Ordinal);

        var run = Harness.Report(program);

        Assert.Empty(run.Result.Diagnostics);
        Assert.Contains(run.Report, one => one.GetMessage(CultureInfo.InvariantCulture)
            .StartsWith("Refused [LinkOutsideUnitTable] Distinct.Skip.Select.Skip", StringComparison.Ordinal));
        Parity.AssertSame(Harness.Classic(program), run.Result);
    }

    [Fact]
    public void TheSameChainWithoutItsSecondSkipIsStillGenerated()
    {
        var program = Program.Replace(".Select(x => Map(x)).Skip(1)", ".Select(x => Map(x))", StringComparison.Ordinal)
            .Replace("END", "First()", StringComparison.Ordinal);

        var run = Parity.Intercepted(
            program,
            left:
            [
                "Distinct.Skip.Select.Take.First LinkOutsideUnitTable", "ToList LinkOutsideUnitTable",
                "Distinct.Skip.Select.First RootTypeNotSupported", "Distinct.Skip.Select.First LinkOutsideUnitTable",
                "Append.Distinct.Skip.Select.First LinkOutsideUnitTable",
            ]);

        Assert.NotEmpty(run.GeneratedSources);
    }
}
