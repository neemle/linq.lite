using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A List<T> subclass under one Append, Prepend or Concat: System.Linq's answers and calls, walked by the twin chain.
public sealed class ForeignListWalkTests
{
    private const string Support = """

        static class T
        {
            public static readonly System.Text.StringBuilder Log = new();

            public static bool Over(int value)
            {
                Log.Append("p").Append(value).Append(' ');
                return value > 2;
            }

            public static int Twice(int value)
            {
                Log.Append("s").Append(value).Append(' ');
                return value * 2;
            }

            public static string Show(IEnumerable<int> values) => "[" + string.Join(",", values) + "]";

            public static void Write(Func<object> go)
            {
                Log.Clear();
                try { Console.WriteLine(go() + " | " + Log); }
                catch (Exception e)
                {
                    Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName + " | " + Log);
                }
            }
        }

        sealed class Plain(IEnumerable<int> items) : List<int>(items);

        class Noisy(IEnumerable<int> items) : List<int>(items), IList<int>, ICollection<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                T.Log.Append("get ");
                return Walked();
            }

            private IEnumerator<int> Walked()
            {
                try
                {
                    for (var at = base.Count - 1; at >= 0; at--)
                    {
                        T.Log.Append("move ");
                        yield return base[at];
                    }
                }
                finally
                {
                    T.Log.Append("dispose ");
                }
            }

            int ICollection<int>.Count
            {
                get
                {
                    T.Log.Append("count ");
                    return base.Count;
                }
            }

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                T.Log.Append("copy").Append(index).Append(' ');
                base.CopyTo(array, index);
            }

            bool ICollection<int>.Contains(int item)
            {
                T.Log.Append("contains ");
                return base.Contains(item);
            }

            int IList<int>.this[int index]
            {
                get
                {
                    T.Log.Append("at").Append(index).Append(' ');
                    return base[index];
                }

                set => base[index] = value;
            }
        }
        """;

    private const string Switched = "Console.WriteLine(AppContext.TryGetSwitch("
        + "\"System.Linq.Enumerable.IsSizeOptimized\", out var on) && on);\n";

    private static readonly string[] Terminals =
    [
        "{0}.Count()", "{0}.LongCount()", "{0}.Sum()", "{0}.Average()", "{0}.Min()", "{0}.Max()", "{0}.Any()",
        "{0}.Any(x => T.Over(x))", "{0}.All(x => T.Over(x))", "{0}.Count(x => T.Over(x))", "{0}.First()",
        "{0}.First(x => T.Over(x))", "{0}.FirstOrDefault()", "{0}.Last()", "{0}.Last(x => T.Over(x))",
        "{0}.LastOrDefault(x => T.Over(x))", "{0}.Single()", "{0}.SingleOrDefault(x => T.Over(x))", "{0}.ElementAt(2)",
        "{0}.ElementAtOrDefault(7)", "{0}.Contains(4)", "T.Show({0}.ToList())", "T.Show({0}.ToArray())",
        "{0}.ToHashSet().Count", "{0}.Aggregate((a, b) => a * 31 + b)", "{0}.Aggregate(7, (a, b) => a * 31 + b)",
        "{0}.Sum(x => T.Twice(x))", "{0}.Min(x => T.Twice(x))", "{0}.Max(x => T.Twice(x))",
        "{0}.ToDictionary(x => x).Count",
    ];

    private static readonly (string Parameters, string Chain)[] Chains =
    [
        ("List<int> source", "source.Append(9)"),
        ("List<int> source", "source.Prepend(9)"),
        ("List<int> source, int[] tail", "source.Concat(tail)"),
        ("List<int> source, List<int> tail", "source.Concat(tail)"),
        ("int[] source, List<int> tail", "source.Concat(tail)"),
    ];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EveryTerminalAnswersAndCallsAsSystemLinqDoes(int chain)
    {
        var source = Program(Chains[chain].Parameters, Chains[chain].Chain);
        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Equal(Numbered(classic.Output), Numbered(generated.Output));
        Parity.AssertIntercepted(classic, generated);
        Assert.Contains(generated.GeneratedSources, text => text.Contains("F.Interceptors.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void TheSizeOptimisedSystemLinqIsAnsweredAsWell(int chain) =>
        SizeOptHost.AssertSame(Program(Chains[chain].Parameters, Chains[chain].Chain));

    // Range and Repeat are intercepted at their own call: beside a list that call is declared once.
    [Theory]
    [InlineData("Enumerable.Range(2, 3)")]
    [InlineData("Enumerable.Repeat(5, 3)")]
    public void AGeneratedOperandBesideASubclassIsInterceptedOnce(string operand)
    {
        var source = Program("List<int> source", "source.Concat(" + operand + ")");

        Parity.AssertIntercepted(Harness.Classic(source), Harness.Run(source));
    }

    // Each line under the terminal that wrote it, so a difference names its site.
    private static IEnumerable<string> Numbered(string output) => output.Split('\n')
        .Skip(1).Select((line, at) => Terminals[at % Terminals.Length] + " #"
            + at.ToString(CultureInfo.InvariantCulture) + ": " + line);

    private static string Program(string parameters, string chain)
    {
        var sites = Terminals.Select((terminal, at) => "public static object S"
            + at.ToString(CultureInfo.InvariantCulture) + "(" + parameters + ") => "
            + string.Format(CultureInfo.InvariantCulture, terminal, chain) + ";");
        var calls = Terminals.Select((_, at) => "T.Write(() => Sites.S" + at.ToString(CultureInfo.InvariantCulture)
            + "(" + Passed(parameters) + "));");
        return "#nullable disable\nusing System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
            + "using System.Linq;\n\n" + Switched + Loops(parameters, string.Join('\n', calls))
            + "\nstatic class Sites\n{\n" + string.Join('\n', sites) + "\n}\n" + Support;
    }

    private static string Passed(string parameters) =>
        string.Join(", ", parameters.Split(", ").Select(parameter => parameter.Split(' ')[^1]));

    // Every mix of an exact list, a subclass that re-implements nothing, one that logs its calls, and no list.
    private static string Loops(string parameters, string calls)
    {
        var opened = parameters.Split(", ").Select(parameter =>
        {
            var name = parameter.Split(' ')[^1];
            return parameter.StartsWith("int[]", StringComparison.Ordinal)
                ? "foreach (var " + name + " in new[] { Array.Empty<int>(), new[] { 3 }, new[] { 5, 2, 4 }, null })"
                : "foreach (var " + name + " in Lists())";
        });
        return string.Join('\n', opened) + "\n{\n" + calls + "\n}\n" + """
            static IEnumerable<List<int>> Lists()
            {
                foreach (var items in new[] { Array.Empty<int>(), new[] { 4 }, new[] { 3, -2, 7, 4 } })
                {
                    yield return new List<int>(items);
                    yield return new Plain(items);
                    yield return new Noisy(items);
                }

                yield return null;
            }
            """;
    }
}
