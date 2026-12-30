using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A Concat of an empty array hands on the other side: a terminal that raises over it leaves as deep as System.Linq.
public sealed class HandedTerminalRaiseTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] none = { };
        int[] some = { 3, 1, 2 };
        var list = new List<int> { 3, 1, 2 };

        """;

    private const string Tail = """

        static bool Boom(int value) => value > 0 ? throw new FormatException() : false;
        static T Generic<T>(T[] one, T[] other, Func<T, bool> test) => one.Concat(other).Single(test);

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go() + " 0"); }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + ":" + e.Message.Replace(' ', '_').Replace('\n', '_') + " "
                    + new System.Diagnostics.StackTrace(e).FrameCount);
            }
        }

        sealed class Throwing : IEqualityComparer<int>
        {
            public bool Equals(int one, int other) => throw new FormatException();
            public int GetHashCode(int value) => throw new FormatException();
        }
        """;

    private static readonly string[] Sources =
    [
        "some.Concat(none)", "none.Concat(some)", "list.Concat(none)", "none.Concat(list)",
    ];

    private static readonly string[] Terminals =
    [
        "First(x => x > 9)", "First(x => x < 3)", "FirstOrDefault(x => Boom(x))", "Last(x => x > 9)",
        "Last(x => x > 2)", "LastOrDefault(x => Boom(x))", "Single()", "SingleOrDefault()", "Single(x => x > 1)",
        "SingleOrDefault(x => x > 9, 7)", "ElementAt(1)", "ElementAt(9)", "ElementAt(^9)",
        "ToHashSet(new Throwing()).Count", "ToDictionary(x => 0).Count", "ToDictionary(x => x, x => Boom(x)).Count",
    ];

    private static string Program { get; } = Head + string.Concat(Rows()) + Tail;

    [Fact]
    public void AnswersAndFailuresAreThoseOfSystemLinqAndLeaveNoDeeper()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(generated.Diagnostics);
        Assert.NotEmpty(generated.GeneratedSources);
        var allowed = Lines(classic.Output);
        var taken = Lines(generated.Output);
        Assert.Equal(allowed.Select(row => row.Answer), taken.Select(row => row.Answer));
        Assert.All(allowed.Zip(taken), pair => Assert.True(
            pair.Second.Frames <= pair.First.Frames, pair.Second + " deeper than " + pair.First));
    }

    private static IEnumerable<string> Rows()
    {
        foreach (var source in Sources)
        {
            foreach (var terminal in Terminals)
            {
                yield return "Row(() => " + source + "." + terminal + ");\n";
            }
        }

        yield return "Row(() => Generic(some, none, x => x > 0));\n";
    }

    private static List<(string Answer, int Frames)> Lines(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' '))
            .Select(parts => (parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture))),
    ];
}
