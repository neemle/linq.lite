using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericSpareChainReleaseTests
{
    private const string Program = """
        using System;
        using System.Linq;
        using System.Reflection;

        var numbers = new[] { 1, 2, 3 };
        Func<int, int> same = x => x;
        Func<int, int> throws = x => throw new InvalidOperationException("lambda");
        Func<int, bool> yes = x => true;
        Show("answer", () => G.Count(numbers, same, same, same, yes));
        Show("lambda at level 3", () => G.Count(numbers, same, same, throws, yes));
        Show("null at level 2", () => G.Count(numbers, same, null!, same, yes));
        Show("null predicate", () => G.Count(numbers, same, same, same, null!));
        Show("answer again", () => G.Count(numbers, same, same, same, yes));
        W.Dump();

        static void Show(string name, Func<int> call)
        {
            try { Console.WriteLine(name + " " + call()); }
            catch (Exception e) { Console.WriteLine(name + " " + e.GetType().Name); }
        }

        static class G
        {
            public static int Count<T>(T[] a, Func<T, T> f, Func<T, T> g, Func<T, T> h, Func<T, bool> p) =>
                a.Select(f).Select(g).Select(h).Where(p).Count();
        }

        static class W
        {
            private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

            private static readonly string[] Links = { "_spare", "_prev", "Sibling" };

            public static void Dump()
            {
                var slots = typeof(G).Assembly.GetTypes()
                    .Where(t => t.IsGenericTypeDefinition)
                    .Select(t => t.MakeGenericType(Enumerable.Repeat(typeof(int), t.GetGenericArguments().Length)
                        .ToArray()))
                    .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                    .Where(f => f.Name.StartsWith("s_free")
                        && f.Name.EndsWith("" + (Environment.CurrentManagedThreadId & 7)));
                foreach (var slot in slots)
                {
                    var node = slot.GetValue(null);
                    Console.WriteLine("slot " + (node is not null));
                    for (; node is not null; node = node.GetType().GetField("_spare", Fields)?.GetValue(node))
                    {
                        Console.WriteLine("level " + node.GetType().GetGenericArguments().Length);
                        foreach (var field in node.GetType().GetFields(Fields)
                            .Where(x => !x.FieldType.IsValueType && !Links.Contains(x.Name)))
                            Console.WriteLine("  " + field.Name + " null " + (field.GetValue(node) is null));
                    }
                }
            }
        }
        """;

    [Fact]
    public void EveryLevelOfTheSpareChainIsClearAndReachableAfterAnswersThrowsAndNullArguments()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("answer 3", lines);
        Assert.Contains("lambda at level 3 InvalidOperationException", lines);
        Assert.Contains("null at level 2 ArgumentNullException", lines);
        Assert.Contains("null predicate ArgumentNullException", lines);
        Assert.Contains("slot True", lines);
        var levels = lines.Where(line => line.StartsWith("level", StringComparison.Ordinal));
        Assert.Equal(new[] { "level 2", "level 3", "level 4", "level 4" }, levels);
        Assert.DoesNotContain(lines, line => line.EndsWith("null False", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.EndsWith("null True", StringComparison.Ordinal));
    }
}
