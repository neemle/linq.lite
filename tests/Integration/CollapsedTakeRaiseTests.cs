using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A Take of no elements behind Append or Prepend hands the terminal an empty array, as System.Linq does: a terminal
// that raises over it raises in its own method, no deeper than System.Linq (LINQ-674).
public sealed class CollapsedTakeRaiseTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] none = { };
        int[] some = { 3, 1, 2 };
        var list = new List<int> { 3, 1, 2 };
        string[] words = { "b", "a" };
        Func<int, int, int> add = (t, x) => t + x;
        foreach (var count in new[] { 0, -1, int.MinValue, 1, 9 })
        {

        """;

    private const string Tail = """
        }

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go() + " 0"); }
            catch (ArgumentException e)
            {
                Console.WriteLine(e.GetType().Name + ":" + e.ParamName + ":" + e.Message.Replace(' ', '_') + " "
                    + new System.Diagnostics.StackTrace(e).FrameCount);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + ":" + e.Message.Replace(' ', '_') + " "
                    + new System.Diagnostics.StackTrace(e).FrameCount);
            }
        }
        """;

    private static readonly string[] Wrapped =
    [
        "none.Append(7)", "none.Prepend(7)", "some.Append(7)", "some.Prepend(7)", "list.Append(7)",
        "list.Prepend(7)", "some.Append(7).Prepend(8)", "none.Prepend(7).Append(8)", "words.Append(\"c\")",
    ];

    private static readonly string[] Terminals =
    [
        "First()", "Last()", "Single()", "ElementAt(0)", "ElementAt(count)", "Min()", "Max()",
        "FirstOrDefault()", "Count()", "ToArray().Length",
    ];

    private static readonly string[] Numbers =
    [
        "Aggregate(add)", "Aggregate(1, add, t => t * 2)", "First(x => x > 0)", "Last(x => x > 0)",
        "Single(x => x > 0)", "Average()", "Sum()",
    ];

    private static string Program { get; } = Head + string.Concat(Rows()) + Tail;

    [Fact]
    public void TheAnswersAndTheFailuresAreThoseOfSystemLinq()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(generated.Diagnostics);
        Assert.NotEmpty(generated.GeneratedSources);
        var allowed = Lines(classic.Output);
        var taken = Lines(generated.Output);
        Assert.Equal(allowed.Select(row => row.Answer), taken.Select(row => row.Answer));
        Assert.Contains(
            allowed,
            row => row.Answer.StartsWith(nameof(InvalidOperationException), StringComparison.Ordinal));
    }

    [Fact]
    public void ATerminalThatRaisesOverTheEmptyResultLeavesNoDeeperThanSystemLinq()
    {
        var allowed = Lines(Harness.Classic(Program).Output);
        var taken = Lines(Harness.Run(Program).Output);

        Assert.Equal(allowed.Count, taken.Count);
        Assert.All(allowed.Zip(taken), pair => Assert.True(
            pair.Second.Frames <= pair.First.Frames, pair.Second + " deeper than " + pair.First));
    }

    [Fact]
    public void EveryChainOfTheProgramIsIntercepted()
    {
        var entries = ReportReader.Chains(Harness.Report(Program).Report);

        Assert.All(
            entries.Where(entry => entry.Chain.Contains(".Take.", StringComparison.Ordinal)),
            entry => Assert.Equal(string.Empty, entry.Reason));
    }

    private static IEnumerable<string> Rows()
    {
        foreach (var wrapped in Wrapped)
        {
            var numbers = wrapped.StartsWith("words", StringComparison.Ordinal) ? [] : Numbers;
            foreach (var terminal in Terminals.Concat(numbers))
            {
                yield return "    Row(() => " + wrapped + ".Take(count)." + terminal + ");\n";
            }
        }
    }

    private static List<(string Answer, int Frames)> Lines(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' '))
            .Select(parts => (parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture))),
    ];
}
