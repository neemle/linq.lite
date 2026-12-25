using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.Integration;

// The new core behind LinqLiteCore: Where and Select over an array into Count and ToArray, against System.Linq.
public sealed class CoreSliceTests
{
    private const string Kernel = " Walk(";

    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            private static readonly List<string> Log = new();

            private static bool Odd(int x)
            {
                Log.Add("p" + x);
                return x == 13 ? throw new InvalidOperationException() : x % 2 == 1;
            }

            private static string Text(int x)
            {
                Log.Add("s" + x);
                return x == 13 ? throw new NotSupportedException() : "v" + x;
            }

            private static string Shown(object? answer)
            {
                if (answer is not Array array)
                {
                    return answer?.ToString() ?? "null";
                }

                var text = array.GetType().Name + " " + array.Length + ":";
                foreach (var item in (IEnumerable)array)
                {
                    text += Shown(item) + ";";
                }

                return text;
            }

            private static void Run(string label, Func<object> query)
            {
                Log.Clear();
                try
                {
                    Console.WriteLine(label + " " + Shown(query()));
                }
                catch (ArgumentNullException error)
                {
                    Console.WriteLine(label + " null " + error.ParamName);
                }
                catch (Exception error)
                {
                    Console.WriteLine(label + " " + error.GetType().Name);
                }

                Console.WriteLine(label + " log " + string.Join(",", Log));
            }

            public static void Main()
            {
                int[] numbers = [1, 2, 3, 4, 5];
                int[] failing = [1, 13, 5];
                int[] none = [];
                int[]? missing = null;
                var many = new int[100];
                for (var at = 0; at < many.Length; at++)
                {
                    many[at] = at + 20;
                }

                string[] words = ["a", "bb", "ccc"];
                int[][] rows = [[1], [2, 3]];
                for (var round = 0; round < 2; round++)
                {
                    Run("where-count", () => numbers.Where(x => Odd(x)).Count());
                    Run("select-count", () => numbers.Select(x => Text(x)).Count());
                    Run("where-where-count", () => numbers.Where(x => x > 1).Where(x => Odd(x)).Count());
                    Run("select-where-count", () => numbers.Select(x => x * 3).Where(x => Odd(x)).Count());
                    Run("where-select-count", () => numbers.Where(x => Odd(x)).Select(x => Text(x)).Count());
                    Run("where-array", () => numbers.Where(x => Odd(x)).ToArray());
                    Run("select-array", () => numbers.Select(x => Text(x)).ToArray());
                    Run("select-select-array", () => numbers.Select(x => x + 1).Select(x => Text(x)).ToArray());
                    Run("where-select-array", () => numbers.Where(x => Odd(x)).Select(x => Text(x)).ToArray());
                    Run("many-array", () => many.Where(x => x % 7 != 0).ToArray());
                    Run("kept-none", () => numbers.Where(x => x > 9).ToArray());
                    Run("words", () => words.Where(w => w.Length > 1).Select(w => (w, w.Length)).ToArray());
                    Run("rows", () => rows.Select(row => row).ToArray());
                    Run("reentered", () => numbers.Where(x => numbers.Where(y => y > x).Count() > 1).Count());
                    Run("empty-count", () => none.Where(x => Odd(x)).Count());
                    Run("empty-array", () => none.Select(x => Text(x)).ToArray());
                    Run("empty-two", () => none.Where(x => Odd(x)).Select(x => Text(x)).ToArray());
                    Run("throw-count", () => failing.Where(x => Odd(x)).Count());
                    Run("throw-sized", () => failing.Select(x => Text(x)).ToArray());
                    Run("throw-gathered", () => failing.Where(x => Odd(x)).ToArray());
                    Run("no-source", () => missing!.Where(x => Odd(x)).Count());
                    Run("no-predicate", () => numbers.Where((Func<int, bool>)null!).Count());
                    Run("no-selector", () => numbers.Select((Func<int, string>)null!).ToArray());
                    Run("no-later", () => numbers.Where(x => Odd(x)).Select((Func<int, int>)null!).Count());
                    Run("no-empty-later", () => none.Where(x => Odd(x)).Select((Func<int, int>)null!).ToArray());
                }

                Run("left-to-the-old-emitter", () => numbers.Where(x => Odd(x)).Sum());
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
    public void TheNewCoreAnswersAsSystemLinqDoes()
    {
        var run = Parity.AssertIntercepted(Harness.Classic(Source), Harness.Run(Source, Switched));

        // 26 chains are taken (one query holds a second one); only the Sum stays with the old emitter.
        Assert.Equal(26, run.GeneratedSources.Count(text => text.Contains(Kernel, StringComparison.Ordinal)));
        Assert.Single(run.GeneratedSources, text => !text.Contains(Kernel, StringComparison.Ordinal));
    }

    // The closure rule of the contract: a source, stage or sink sees its own node, never the chain around it.
    [Theory]
    [InlineData("Sources")]
    [InlineData("Stages")]
    [InlineData("Sinks")]
    public void NoRoleReadsItsNeighbours(string role)
    {
        var files = Directory.GetFiles(Path.Join(RepoRoot.Find(), "src", "Emit", "Core", role), "*.cs");

        Assert.NotEmpty(files);
        Assert.All(files, file => Assert.All(
            new[] { "ChainPlan", "ChainShape", "CorePlan" },
            seen => Assert.DoesNotContain(seen, File.ReadAllText(file), StringComparison.Ordinal)));
    }

    [Fact]
    public void TheNewCoreIsOffByDefault()
    {
        var run = Parity.Intercepted(Source);

        Assert.DoesNotContain(run.GeneratedSources, text => text.Contains(Kernel, StringComparison.Ordinal));
    }
}
