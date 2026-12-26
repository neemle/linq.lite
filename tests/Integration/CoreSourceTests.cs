using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Emit.Core;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.Integration;

// The sources of the new core behind LinqLiteCore: list, Range and Repeat chains against System.Linq.
public sealed class CoreSourceTests
{
    private const string Kernel = " Walk(";

    // A list's three views and the guard on the size switch, and the two generated roots as intercepted calls.
    private static readonly string[] Views =
    [
        "ReadOnlySpan<int> items", "List<int> items, ", "int size", "Mode.IsSizeOptimized || ",
        "Range(int start, int count)", "Repeat(string element, int count)", "Enumerable.Range(start, count)",
    ];

    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public sealed class Plain : List<int>
        {
        }

        public sealed class Backwards : List<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                for (var at = Count - 1; at >= 0; at--)
                {
                    yield return this[at];
                }
            }
        }

        public static class Program
        {
            private static readonly List<string> Log = new();
            private static readonly int[][] Shapes = { new int[0], new[] { 1 }, new[] { 1, 2, 3, 4, 5 } };
            private static List<int> Live = new();
            private static int Change;

            // The second call of a lambda changes the list: its length, an element, both, or throws.
            private static void Touch(string seen)
            {
                Log.Add(seen);
                if (Log.Count != 2)
                {
                    return;
                }

                switch (Change)
                {
                    case 1:
                        Live.Add(90);
                        Live[Live.Count - 2] = 71;
                        break;
                    case 2:
                        Live[Live.Count - 1] = 73;
                        break;
                    case 3:
                        Live.RemoveAt(0);
                        break;
                    case 4:
                        Live.Clear();
                        break;
                    case 5:
                        throw new NotSupportedException();
                }
            }

            private static bool Odd(int x)
            {
                Touch("p" + x);
                return x % 2 == 1;
            }

            private static bool Small(int x)
            {
                Touch("q" + x);
                return x < 100;
            }

            private static int Ten(int x)
            {
                Touch("s" + x);
                return x * 10;
            }

            private static string Shown(object? answer)
            {
                if (answer is not Array array)
                {
                    return answer?.ToString() ?? "null";
                }

                var text = array.GetType().Name + " " + array.Length + ":";
                foreach (var item in array)
                {
                    text += Shown(item) + ";";
                }

                return text;
            }

            private static void Answer(string label, Func<object> query)
            {
                Log.Clear();
                try
                {
                    Console.WriteLine(label + " " + Shown(query()));
                }
                catch (ArgumentException error)
                {
                    Console.WriteLine(label + " " + error.GetType().Name + " " + error.ParamName);
                }
                catch (Exception error)
                {
                    Console.WriteLine(label + " " + error.GetType().Name);
                }

                Console.WriteLine(label + " log " + string.Join(",", Log));
            }

            private static void Run(string label, Func<object> query)
            {
                for (var shape = 0; shape < Shapes.Length; shape++)
                {
                    for (Change = 0; Change <= 5; Change++)
                    {
                        Live = new List<int>(Shapes[shape]);
                        Answer(label + " " + shape + " " + Change, query);
                        Console.WriteLine(string.Join(",", Live));
                    }
                }

                Change = 0;
            }

            private static void Generated()
            {
                foreach (var count in new[] { 0, 1, 5 })
                {
                    for (Change = 0; Change <= 5; Change += 5)
                    {
                        var at = " " + count + " " + Change;
                        Answer("r-where-count" + at, () => Enumerable.Range(3, count).Where(x => Odd(x)).Count());
                        Answer("r-select-count" + at, () => Enumerable.Range(3, count).Select(x => Ten(x)).Count());
                        Answer("r-where-array" + at, () => Enumerable.Range(3, count).Where(x => Odd(x)).ToArray());
                        Answer("r-select-array" + at, () => Enumerable.Range(3, count).Select(x => Ten(x)).ToArray());
                        Answer("r-select-where-array" + at,
                            () => Enumerable.Range(3, count).Select(x => Ten(x)).Where(x => Small(x)).ToArray());
                        Answer("p-where-count" + at, () => Enumerable.Repeat(7, count).Where(x => Odd(x)).Count());
                        Answer("p-select-count" + at, () => Enumerable.Repeat(7, count).Select(x => Ten(x)).Count());
                        Answer("p-select-array" + at, () => Enumerable.Repeat(7, count).Select(x => Ten(x)).ToArray());
                        Answer("p-text-array" + at,
                            () => Enumerable.Repeat("a", count).Select(w => w + Ten(1)).ToArray());
                        Answer("p-where-array" + at,
                            () => Enumerable.Repeat((string?)null, count).Where(w => w is null).ToArray());
                    }
                }

                Change = 0;
                Answer("r-edge", () => Enumerable.Range(int.MaxValue - 2, 3).Select(x => Ten(x)).ToArray());
                Answer("r-past", () => Enumerable.Range(int.MaxValue, 2).Where(x => Odd(x)).Count());
                Answer("r-below", () => Enumerable.Range(0, -1).Where((Func<int, bool>)null!).Count());
                Answer("p-below", () => Enumerable.Repeat(1, -1).Select(x => Ten(x)).ToArray());
                Answer("r-no-predicate", () => Enumerable.Range(0, 3).Where((Func<int, bool>)null!).Count());
                Answer("p-no-empty-later",
                    () => Enumerable.Repeat(1, 0).Select(x => Ten(x)).Where((Func<int, bool>)null!).ToArray());
                Change = 5;
                Answer("p-huge", () => Enumerable.Repeat(1, int.MaxValue).Select(x => Ten(x)).ToArray());
                Change = 0;
            }

            private static int Nested(int depth) =>
                Live.Where(x => depth > 0 ? Nested(depth - 1) > x : x > 1).Count();

            public static void Main()
            {
                Run("where-count", () => Live.Where(x => Odd(x)).Count());
                Run("where-where-count", () => Live.Where(x => Odd(x)).Where(x => Small(x)).Count());
                Run("select-count", () => Live.Select(x => Ten(x)).Count());
                Run("select-select-count", () => Live.Select(x => Ten(x)).Select(x => Ten(x)).Count());
                Run("where-select-count", () => Live.Where(x => Odd(x)).Select(x => Ten(x)).Count());
                Run("select-where-count", () => Live.Select(x => Ten(x)).Where(x => Small(x)).Count());
                Run("where-array", () => Live.Where(x => Odd(x)).ToArray());
                Run("where-where-array", () => Live.Where(x => Odd(x)).Where(x => Small(x)).ToArray());
                Run("select-array", () => Live.Select(x => Ten(x)).ToArray());
                Run("select-select-array", () => Live.Select(x => Ten(x)).Select(x => Ten(x)).ToArray());
                Run("where-select-array", () => Live.Where(x => Odd(x)).Select(x => Ten(x)).ToArray());
                Run("select-where-array", () => Live.Select(x => Ten(x)).Where(x => Small(x)).ToArray());
                Run("three-array", () => Live.Where(x => Odd(x)).Select(x => Ten(x)).Where(x => Small(x)).ToArray());

                for (var round = 0; round < 2; round++)
                {
                    Generated();
                    Live = new List<int> { 1, 2, 3, 4, 5 };
                    Answer("nested", () => Nested(2));
                    List<string> words = new() { "a", "bb", "ccc" };
                    Answer("words", () => words.Where(w => w.Length > 1).Select(w => (w, w.Length)).ToArray());
                    var plain = new Plain { 1, 2, 3 };
                    var back = new Backwards { 1, 2, 3 };
                    Answer("plain-count", () => plain.Where(x => Odd(x)).Count());
                    Answer("plain-later", () => plain.Select(x => Ten(x)).Where(x => Small(x)).ToArray());
                    Answer("back-array", () => back.Select(x => Ten(x)).Where(x => Small(x)).ToArray());
                    Answer("back-count", () => back.Where(x => Odd(x)).Where(x => Small(x)).Count());
                    List<int>? missing = null;
                    Answer("no-source", () => missing!.Where(x => Odd(x)).Count());
                    Answer("no-predicate", () => Live.Where((Func<int, bool>)null!).Count());
                    Answer("no-selector", () => Live.Select((Func<int, int>)null!).ToArray());
                    Answer("no-later", () => Live.Where(x => Odd(x)).Select((Func<int, int>)null!).Count());
                    Answer("no-plain-later", () => plain.Where(x => Odd(x)).Select((Func<int, int>)null!).Count());
                    var none = new List<int>();
                    Answer("no-empty-later", () => none.Select(x => Ten(x)).Where((Func<int, bool>)null!).ToArray());
                }
            }
        }
        """;

    private static readonly Dictionary<string, string> Switched = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteCore"] = "true",
    };

    [Fact]
    public void ChainsOverEachSourceAnswerAsSystemLinqDoes()
    {
        var run = Parity.AssertIntercepted(Harness.Classic(Source), Harness.Run(Source, Switched));

        var written = run.GeneratedSources.Select(text => Regex.Replace(text, @"\s+", " ")).ToList();
        Assert.All(written, text => Assert.Contains(Kernel, text, StringComparison.Ordinal));
        Assert.All(Views, view => Assert.Contains(written, text => text.Contains(view, StringComparison.Ordinal)));
    }

    [Fact]
    public void NoSourceReadsAStageASinkOrThePlan()
    {
        var folder = Path.Join(RepoRoot.Find(), "src", "Emit", "Core", "Sources");
        var sources = Directory.GetFiles(folder, "*Source.cs");

        Assert.NotEmpty(sources);
        Assert.All(sources, file => Assert.All(
            new[] { "StageNode", "IStage", "SinkNode", "ISink", "CorePlan", "ChainPlan", "PlanSegment" },
            seen => Assert.DoesNotContain(seen, File.ReadAllText(file), StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(TerminalKind.CountPredicate, "predicate", null, 1)]
    [InlineData(TerminalKind.SequenceEqual, "second", null, 1)]
    [InlineData(TerminalKind.ContainsComparer, "value", "comparer", 0)]
    public void OnlyWhatSystemLinqRefusesIsChecked(TerminalKind kind, string first, string? second, int refused)
    {
        var sink = Sink(kind, second is null ? [first] : [first, second]);

        Assert.Equal(refused, FrameArguments.Checks(sink).Count());
    }

    [Fact]
    public void AnArgumentNamedAsALoopLocalIsRenamedForTheLoopOnly()
    {
        var plan = new CorePlan([], Sink(TerminalKind.ElementAt, ["index"]));

        var loop = FrameArguments.InTheLoop(plan);

        Assert.Equal("given_index", Assert.Single(loop.Sink.Arguments).Name);
        Assert.Equal("index", Assert.Single(plan.Sink.Arguments).Name);
    }

    private static SinkNode Sink(TerminalKind kind, string[] arguments) => new(
        kind,
        "int",
        null!,
        EquatableArray.From(arguments.Select(name => new TerminalArgument(name, "int"))));
}
