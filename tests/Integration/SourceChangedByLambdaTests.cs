using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SourceChangedByLambdaTests
{
    private static readonly string[] FromTheEnd =
    [
        "T.List.Where(x => T.W(x)).ElementAt(^1)",
        "T.List.Where(x => T.W(x)).ElementAtOrDefault(^2)",
        "T.List.Where(x => T.W(x)).ElementAtOrDefault(^9)",
        "T.List.Where(x => T.W(x)).Select(x => T.S(x)).ElementAt(^1)",
        "T.List.Where(x => T.W(x)).Where(x => T.W(x)).ElementAt(^1)",
        "T.List.Where(x => T.W(x)).Skip(1).ElementAt(^1)",
        "T.List.Where(x => T.W(x)).Take(3).ElementAt(^1)",
        "T.List.Where(x => T.W(x)).ElementAt(2)",
        "T.List.Where(x => T.W(x)).ElementAt((Index)1)",
    ];

    private static readonly string[] Firsts =
    [
        "T.List.Skip(1)", "T.List.Take(4)", "T.List.Take(1..4)", "T.List.SkipLast(1)", "T.List.TakeLast(3)",
        "T.Array", "T.Array.Skip(1)", "T.Array.Take(4)", "T.Array.SkipLast(1)", "T.Array.Append(8)",
        "T.Array.Concat(T.Other)",
    ];

    private static readonly string[] Joins =
    [
        "T.Array.Join(T.Other, x => T.W(x) ? x % 4 : 0, y => T.S(y) % 4, (x, y) => x * 100 + y).ToArray()",
        "T.Array.Join(T.Other, x => x % 4, y => T.S(y) % 4, (x, y) => x * 100 + y).First()",
        "T.Array.LeftJoin(T.Other, x => x, y => T.S(y), (x, y) => x * 100 + y).ToList()",
        "T.Array.GroupJoin(T.Other, x => x % 4, y => T.S(y) % 4, (x, g) => x * 100 + T.Count(g)).ToArray()",
        "T.Array.GroupJoin(T.Other, x => x % 4, y => T.S(y) % 4, (x, g) => x * 100 + T.Count(g)).First()",
    ];

    [Fact]
    public void AnIndexFromTheEndSeesAChangeToAFilteredList() => Check(FromTheEnd, "add");

    [Fact]
    public void SequenceEqualReadsItsFirstSequenceWhereSystemLinqDoes()
    {
        var chains = Firsts.SelectMany(first => new[]
        {
            first + ".SequenceEqual(T.Other.Select(y => T.S(y)))",
            first + ".SequenceEqual(T.List.Select(y => T.S(y)))",
            first + ".SequenceEqual(T.Array.Where(y => T.W(y)))",
        });

        Check([.. chains], "add", "set", "clear");
    }

    [Fact]
    public void AJoinOverABareArrayReadsItsFirstElementBehindTheInnerSide() => Check(Joins, "set");

    private static void Check(IReadOnlyList<string> chains, params string[] changes)
    {
        var program = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var change in changes)
        {
            foreach (var chain in chains)
            {
                program.Append(Site(chain, change));
            }
        }

        var result = Parity.Intercepted(program.Append('\n').Append(Helpers).ToString());

        Assert.Null(result.Failure);
        Assert.True(Parity.InterceptorCount(result) >= chains.Count, "A chain was not intercepted.");
    }

    private static string Site(string chain, string change)
    {
        var shown = "\"" + chain + " " + change + " \" + at + \"";
        return "foreach (var at in new[] { 1, 2, 3, 5, 7 })\n{\n    T.Reset(at, \"" + change + "\");\n"
            + "    try { Console.WriteLine(" + shown + " = \" + T.Show(" + chain + ") + T.Log); }\n"
            + "    catch (Exception e)\n    {\n"
            + "        Console.WriteLine(" + shown + " ! \" + e.GetType().FullName + T.Log);\n    }\n}\n";
    }

    private const string Helpers = """
        static class T
        {
            public static List<int> List = new();
            public static int[] Array = [];
            public static List<int> Other = new();
            public static string Log = "";
            private static int calls;
            private static int changeAt;
            private static string change = "";

            public static void Reset(int at, string how)
            {
                List = new List<int> { 3, 1, 4, 1, 5, 2 };
                Array = [3, 1, 4, 1, 5, 2];
                Other = new List<int> { 5, 3, 9, 1 };
                Log = " |";
                calls = 0;
                changeAt = at;
                change = how;
            }

            public static bool W(int x)
            {
                Tick("w", x);
                return x > 0;
            }

            public static int S(int x)
            {
                Tick("s", x);
                return x;
            }

            public static int Count(IEnumerable<int> items)
            {
                var count = 0;
                foreach (var _ in items)
                {
                    count++;
                }

                return count;
            }

            public static string Show(object value) =>
                value is IEnumerable<int> items ? string.Join(",", items) : value.ToString()!;

            private static void Tick(string name, int x)
            {
                Log += " " + name + x;
                if (++calls != changeAt)
                {
                    return;
                }

                if (change == "add")
                {
                    List.Add(9);
                    System.Array.Reverse(Array);
                }
                else if (change == "set")
                {
                    List[0] = 43;
                    Array[0] = 43;
                }
                else
                {
                    List.Clear();
                    System.Array.Fill(Array, 3);
                }
            }
        }
        """;
}
