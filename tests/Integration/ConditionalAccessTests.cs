using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConditionalAccessTests
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    private const string Members = """

        sealed class Holder(int[] items)
        {
            public int[] Items => items;

            public int[]? Maybe => items.Length > 9 ? items : null;

            public Holder? Next => this;
        }

        static class S
        {
            public static int Said(string name, int value) { Console.WriteLine(name); return value; }

            public static Func<int, bool> Made(string name) { Console.WriteLine(name); return x => T.P(x); }

            public static void Try(Func<object?> call)
            {
                try
                {
                    var value = call();
                    Console.WriteLine(value is IEnumerable<int> many ? string.Join(",", many) : value ?? "null");
                }
                catch (ArgumentException x) { Console.WriteLine(x.GetType().Name + " " + x.ParamName); }
                catch (InvalidOperationException x) { Console.WriteLine(x.GetType().Name); }
            }
        }
        """;

    public static TheoryData<string, string> Forms => new()
    {
        { "n?.Where(" + P + ").Count()", "Where.Count" },
        { "n?.Where(" + P + ")?.Count()", "Where.Count" },
        { "n?.Where(" + P + ").Select(" + F + ").Sum()", "Where.Select.Sum" },
        { "n?.Where(" + P + ")?.Select(" + F + ")?.Sum()", "Where.Select.Sum" },
        { "a.Where(" + P + ")?.Count()", "Where.Count" },
        { "a.Where(" + P + ").Select(" + F + ")?.Skip(1).Count()", "Where.Select.Skip.Count" },
        { "l?.Where(" + P + ").First()", "Where.First" },
        { "l?.Select(" + F + ")?.ToList()", "Select.ToList" },
        { "l?.Skip(1).Take(2)?.ToArray()", "Skip.Take.ToArray" },
        { "h?.Items.Where(" + P + ").Count()", "Where.Count" },
        { "h?.Maybe?.Where(" + P + ").Count()", "Where.Count" },
        { "h?.Next?.Items.Where(" + P + ").ToList().Count", "Where.ToList" },
        { "h?.Next!.Items.Where(" + P + ")?.Any()", "Where.Any" },
        { "j?[0].Where(" + P + ").Count()", "Where.Count" },
        { "j?[S.Said(\"index\", 1)]?.Where(" + P + ")?.Count().ToString()", "Where.Count" },
        { "n?.Append(S.Said(\"item\", 4)).Count()", "Append.Count" },
        { "n?.Concat(a).Sum()", "Concat.Sum" },
        { "n?.Where(S.Made(\"where\")).Skip(S.Said(\"skip\", 1)).Count(S.Made(\"count\"))", "Where.Skip.Count" },
        { "n?.Where((Func<int, bool>)null!).Count()", "Where.Count" },
        { "n?.Where(" + P + ").First(x => x > 9)", "Where.First" },
        { "Enumerable.Where(a, " + P + ")?.Count()", "Where.Count" },
        { "a.Select(x => n?.Where(y => y > x).Count() ?? -1).Sum()", "Select.Sum Where.Count" },
    };

    public static TheoryData<string> Terminals =>
        [.. TerminalForms.Tabled.Where(kind => !TerminalForms.Builds(kind)).Select(kind => kind.ToString())];

    [Theory]
    [MemberData(nameof(Forms))]
    public void AChainBehindAConditionalAccessIsInterceptedAndANullSourceCallsNothing(string call, string chains) =>
        ContinuedTerminalRun.Intercepted(Program(call), chains.Split(' '));

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryTerminalBehindAConditionalAccessIsIntercepted(string name)
    {
        var kind = Enum.Parse<TerminalKind>(name);
        var call = TerminalForms.Method(kind) + "(" + Arguments(kind) + ")";

        ContinuedTerminalRun.Intercepted(
            Program("n?.Where(" + P + ")." + call, "l?.Select(" + F + ")?." + call),
            "Where." + TerminalForms.Method(kind), "Select." + TerminalForms.Method(kind));
    }

    [Fact]
    public void AGenericSiteBehindAConditionalAccessIsIntercepted()
    {
        const string generic = """

            static class G
            {
                public static int? Kept<T>(T[]? items, Func<T, bool> keep) => items?.Where(keep).Count();

                public static List<T>? Mapped<T>(List<T>? items, Func<T, T> map) => items?.Select(map)?.ToList();
            }
            """;

        ContinuedTerminalRun.Intercepted(
            Program("G.Kept(n, " + P + ")", "G.Mapped(l, " + F + ")") + generic, "Where.Count", "Select.ToList");
    }

    [Theory]
    [InlineData("(n?.Where(" + P + "))!.Count()")]
    [InlineData("Enumerable.Count(n?.Where(" + P + ")!)")]
    public void AConditionalAccessTakenAsAWholeIsARootOfAnotherType(string call)
    {
        var source = Program(call);

        Parity.Untouched(source);
        Assert.Equal(
            [("RootTypeNotSupported", "Count"), ("NoTerminal", "Where")],
            ReportReader.Chains(Harness.Report(source).Report)
                .OrderByDescending(entry => entry.Reason, StringComparer.Ordinal)
                .Select(entry => (entry.Reason, entry.Chain)));
    }

    private static string Arguments(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => "x => T.Q(x)",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => "3",
        TerminalArgumentForm.Fold => "(t, x) => t + x",
        TerminalArgumentForm.SeededFold => "7, (t, x) => t + x",
        TerminalArgumentForm.SelectedFold => "7, (t, x) => t + x, t => t + 1",
        _ => string.Empty,
    };

    private static string Program(params string[] calls) => ChainPrograms.Wrap(
        ChainPrograms.Array(3),
        """
        foreach (var n in new[] { a, null })
        {
            var l = n is null ? null : new List<int>(n);
            var h = n is null ? null : new Holder(n);
            var j = n is null ? null : new[] { n, a };

        """
        + string.Concat(calls.Select(call => "    S.Try(() => " + call + ");\n"))
        + "    _ = (l, h, j);\n}" + Members);
}
