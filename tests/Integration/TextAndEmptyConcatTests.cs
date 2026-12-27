using System.Globalization;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// A string part of Append, Prepend or Concat is read by its own members (LINQ-425), and Aggregate over Concat of
// two empty arrays raises and selects in the interceptor, no deeper than inside System.Linq (LINQ-353).
public sealed class TextAndEmptyConcatTests
{
    private const string Text = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var more = new[] { 'x', 'y' };
        var none = Array.Empty<char>();
        IEnumerable<char> Lazy(string from) { foreach (var x in from) { Console.Write("<" + x); yield return x; } }
        foreach (var text in new[] { "abc", "d", "" })
        {
            Row(() => text.Append('z').Count());
            Row(() => text.Append('z').Any());
            Row(() => text.Append('z').First());
            Row(() => text.Append('z').FirstOrDefault());
            Row(() => text.Append('z').Last());
            Row(() => text.Append('z').Contains('c'));
            Row(() => text.Append('z').Contains('z'));
            Row(() => text.Prepend('a').Count());
            Row(() => text.Prepend('a').LastOrDefault());
            Row(() => text.Prepend('a').Last());
            Row(() => text.Prepend('a').Contains('c'));
            foreach (var at in new[] { int.MinValue, -1, 0, 1, 3, 4, 9 })
            {
                Row(() => text.Append('z').ElementAt(at));
                Row(() => text.Append('z').ElementAtOrDefault(at));
                Row(() => text.Prepend('a').ElementAt(at));
                Row(() => text.Prepend('a').ElementAtOrDefault(at));
                Row(() => text.Concat("xy").ElementAt(at));
                Row(() => text.Concat("").ElementAtOrDefault(at));
                Row(() => text.Concat(more).ElementAtOrDefault(at));
                Row(() => more.Concat(text).ElementAtOrDefault(at));
            }

            foreach (var other in new[] { "xy", "" })
            {
                Row(() => text.Concat(other).Count());
                Row(() => text.Concat(other).Any());
                Row(() => text.Concat(other).First());
                Row(() => text.Concat(other).FirstOrDefault());
                Row(() => text.Concat(other).FirstOrDefault('q'));
                Row(() => text.Concat(other).Last());
                Row(() => text.Concat(other).LastOrDefault());
                Row(() => text.Concat(other).LastOrDefault('q'));
                Row(() => text.Concat(other).Contains('y'));
                Row(() => none.Concat(other).Any());
                Row(() => none.Concat(other).LastOrDefault());
            }

            Row(() => text.Concat(none).Count());
            Row(() => text.Concat(none).Any());
            Row(() => text.Concat(none).First());
            Row(() => text.Concat(none).Last());
            Row(() => none.Concat(text).Contains('c'));
            Row(() => text.Concat(Lazy("xy")).Any());
            Row(() => text.Concat(Lazy("xy")).FirstOrDefault());
            Row(() => text.Concat(Lazy("xy")).LastOrDefault());
            Row(() => text.Concat(Lazy("xy")).Count());
            Row(() => text.Concat(Lazy("xy")).Contains('c'));
        }

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + " " + (e is ArgumentException named ? named.ParamName : ""));
            }
        }
        """;

    private const string Empty = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var a = new int[0];
        var b = new int[0];
        var one = new[] { 1 };
        var list = new List<int>();
        Func<int, int, int> fold = (t, x) => t + x;
        Func<int, int> boom = _ => throw new NotSupportedException();
        Row(() => a.Concat(b).Aggregate(fold));
        Row(() => a.Concat(b).Aggregate(7, fold));
        Row(() => a.Concat(b).Aggregate(7, fold, t => t + 1));
        Row(() => a.Concat(b).Aggregate(7, fold, boom));
        Row(() => list.Concat(b).Aggregate(fold));
        Row(() => list.Concat(b).Aggregate(7, fold, boom));
        Row(() => a.Concat(one).Aggregate(fold));
        Row(() => one.Concat(b).Aggregate(7, fold, t => t + 1));
        Row(() => a.Concat(b).First());
        Row(() => a.Concat(b).Last());
        Row(() => a.Concat(b).Single());
        Row(() => a.Concat(b).First(x => x > 0));
        Row(() => a.Concat(b).Last(x => x > 0));
        Row(() => a.Concat(b).Single(x => x > 0));
        Row(() => a.Concat(b).ElementAt(0));
        Row(() => a.Concat(b).Min());
        Row(() => a.Concat(b).Max());
        Row(() => a.Concat(b).Average());
        Row(() => a.Concat(b).Max(x => (long)x));
        Row(() => a.Concat(b).MaxBy(x => x));
        Row(() => a.Concat(b).FirstOrDefault());
        Row(() => a.Concat(b).SingleOrDefault());
        Row(() => list.Concat(b).Max());
        Row(() => list.Concat(b).Single(x => x > 0));
        Row(() => new string[0].Concat(new string[0]).Max());
        Row(() => new string[0].Concat(new string[0]).MinBy(x => x));
        Row(() => new int?[0].Concat(new int?[0]).Average());

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go() + " 0"); }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + " " + new System.Diagnostics.StackTrace(e).FrameCount);
            }
        }
        """;

    [Fact]
    public void AStringPartOfAWrapperIsAnsweredAsBySystemLinq() => Parity.Intercepted(
        Text,
        left:
        [
            "Concat.Any LinkOutsideUnitTable", "Concat.Any TerminalNotEmitted",
            "Concat.Contains LinkOutsideUnitTable", "Concat.ElementAtOrDefault LinkOutsideUnitTable",
            "Concat.LastOrDefault LinkOutsideUnitTable", "Concat.LastOrDefault TerminalNotEmitted",
        ]);

    // The lambda that raised, the method that called it, the lambda of the row and the row: a method compiled
    // unoptimised always leaves its frame, though System.Linq, compiled optimised, may jump into the lambda instead.
    private const int UnderAnUnoptimisedCall = 4;

    [Theory]
    [InlineData(OptimizationLevel.Debug)]
    [InlineData(OptimizationLevel.Release)]
    public void AnAggregateOverNoOperandsLeavesNoDeeperThanSystemLinq(OptimizationLevel level)
    {
        var classic = Harness.Classic(Empty);
        var generated = Harness.Run(Empty, level);

        Assert.Empty(generated.Diagnostics);
        Assert.NotEmpty(generated.GeneratedSources);
        var allowed = Rows(classic.Output);
        var taken = Rows(generated.Output);
        Assert.Equal(allowed.Select(row => row.Answer), taken.Select(row => row.Answer));
        Assert.All(allowed.Zip(taken), pair => Assert.True(
            pair.Second.Frames <= Floor(pair.First, level), pair.Second + " deeper than " + pair.First));
    }

    private static int Floor((string Answer, int Frames) allowed, OptimizationLevel level) =>
        level == OptimizationLevel.Debug && allowed.Answer == nameof(NotSupportedException)
            ? Math.Max(allowed.Frames, UnderAnUnoptimisedCall)
            : allowed.Frames;

    private static List<(string Answer, int Frames)> Rows(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' '))
            .Select(parts => (parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture))),
    ];
}
