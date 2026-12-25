using System.Text;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// The lambda terminals behind a Select at a generic site answer as System.Linq whatever level compiles them.
public sealed class LambdaTerminalLevelTests
{
    // W Where, S Select, K Skip(1), T Take(4).
    private static readonly string[] Layouts =
        ["S", "WS", "SW", "SSW", "WSWS", "SK", "KS", "ST", "WSK", "SKW", "WTS", "SWKT"];

    private static readonly string[] Terminals =
        ["Sum()", "Count(q)", "Any(q)", "All(q)", "Aggregate(f)", "Aggregate(7L, g)", "Aggregate(7L, g, r)"];

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@
        delegate object Site(
            ROOT<int> a, Func<int, bool> w, Func<int, int> s, Func<int, bool> p, Func<int, int> m,
            Func<int, bool> q, Func<int, int, int> f, Func<long, int, long> g, Func<long, string> r);

        sealed record Given
        {
            public ROOT<int> A { get; init; } = Log.Full();
            public Func<int, bool> W { get; init; } = x => Log.Add("w", x) && x != 2;
            public Func<int, int> S { get; init; } = x => Log.Add("s", x) ? x * 10 : 0;
            public Func<int, bool> P { get; init; } = x => Log.Add("p", x) && x % 3 != 0;
            public Func<int, int> M { get; init; } = x => Log.Add("m", x) ? x + 1 : 0;
            public Func<int, bool> Q { get; init; } = x => Log.Add("q", x) && x > 11;
            public Func<int, int, int> F { get; init; } = (t, x) => Log.Add("f", x) ? t * 31 + x : 0;
            public Func<long, int, long> G { get; init; } = (t, x) => Log.Add("g", x) ? t * 31 + x : 0;
            public Func<long, string> R { get; init; } = t => Log.Add("r", 0) ? "<" + t + ">" : "";
        }

        static class Log
        {
            private static string s_text = "";
            private static int s_hits;

            public static ROOT<int> Full() => MADE;

            public static bool Add(string tag, int value)
            {
                s_text += tag + value + ";";
                return true;
            }

            private static bool Second() => ++s_hits == 2 ? throw new InvalidOperationException() : true;

            private static void Change(ROOT<int> a, int x) { CHANGE; }

            public static void Every(string name, Site site)
            {
                var none = new Given { A = EMPTY };
                Func<int, bool> no = x => !Add("n", x);
                Func<int, bool> yes = x => Add("y", x);
                Given[] cases =
                [
                    new(), none, new() { A = null! }, new() { W = null! }, new() { S = null! }, new() { P = null! },
                    new() { M = null! }, new() { Q = null! }, new() { F = null! }, new() { G = null! },
                    new() { R = null! }, none with { Q = null!, F = null!, G = null! }, none with { R = null! },
                    new() { W = no }, new() { P = no }, new() { Q = no }, new() { Q = yes },
                    new() { W = x => Second() }, new() { S = x => Second() ? x : 0 }, new() { P = x => Second() },
                    new() { M = x => Second() ? x : 0 }, new() { Q = x => Second() && x < 0 },
                    new() { Q = x => Second() }, new() { F = (t, x) => Second() ? t : 0 },
                    new() { G = (t, x) => Second() ? t : 0 }, new() { R = t => throw new InvalidOperationException() },
                ];
                foreach (var given in cases)
                {
                    Show(name, site, given);
                    Show(name, site, new Given());
                }

                var a = Full();
                Show(name, site, new() { A = a, S = x => { Change(a, x); return x; } });
                a = Full();
                Show(name, site, new()
                {
                    A = a,
                    Q = x => { Change(a, x); return x < 0; },
                    F = (t, x) => { Change(a, x); return t; },
                    G = (t, x) => { Change(a, x); return t; },
                });
                var depth = 0;
                string Inner() => depth++ > 1 ? "" : "[" + Go(site, new Given()) + "]";
                Show(name, site, new()
                {
                    Q = x => Add(Inner(), x) && x > 11,
                    F = (t, x) => Add(Inner(), x) ? t + x : 0,
                    G = (t, x) => Add(Inner(), x) ? t + x : 0,
                });
                Show(name, site, new Given());
            }

            private static object Go(Site site, Given given) => site(
                given.A, given.W, given.S, given.P, given.M, given.Q, given.F, given.G, given.R);

            private static void Show(string name, Site site, Given given)
            {
                s_text = "";
                s_hits = 0;
                string answer;
                try { answer = Go(site, given).ToString()!; }
                catch (ArgumentNullException e) { answer = "null " + e.ParamName; }
                catch (InvalidOperationException e) { answer = e.GetType().Name; }
                Console.WriteLine(name + " " + answer + " " + s_text);
            }
        }

        static class Sites
        {
        @METHODS@}
        """;

    [Theory]
    [InlineData(OptimizationLevel.Debug, false, "IStepped")]
    [InlineData(OptimizationLevel.Debug, true, "IStepped")]
    [InlineData(OptimizationLevel.Release, false, "IFused")]
    [InlineData(OptimizationLevel.Release, true, "IFused")]
    public void EveryLambdaTerminalBehindASelectAnswersAsSystemLinqAtBothLevels(
        OptimizationLevel level,
        bool list,
        string form)
    {
        var source = Source(list);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source, level);

        Parity.AssertIntercepted(classic, generated);
        Assert.Null(generated.Failure);
        Assert.Equal(Layouts.Length * Terminals.Length, generated.GeneratedSources.Length);
        Assert.All(generated.GeneratedSources, text => Assert.Contains(form, text, StringComparison.Ordinal));
        Assert.Equal(
            Terminals.Length * Layouts.Sum(layout => layout.Length + 1),
            Parity.InterceptorCount(generated));
    }

    private static string Source(bool list)
    {
        var calls = new StringBuilder();
        var methods = new StringBuilder();
        var index = 0;
        foreach (var layout in Layouts)
        {
            foreach (var terminal in Terminals)
            {
                var name = "N" + index++;
                calls.Append("Log.Every(\"" + layout + " " + terminal + "\", Sites." + name + ");\n");
                methods.Append("    public static object " + name + "<T>(\n        ROOT<T> a, Func<T, bool> w,"
                    + " Func<T, int> s, Func<int, bool> p, Func<int, int> m,\n        Func<int, bool> q,"
                    + " Func<int, int, int> f, Func<long, int, long> g, Func<long, string> r) =>\n        a"
                    + Links(layout) + "." + terminal + ";\n");
            }
        }

        var source = Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@METHODS@", methods.ToString(), StringComparison.Ordinal)
            .Replace("MADE", list ? "new() { 1, 2, 3, 4, 5 }" : "[1, 2, 3, 4, 5]", StringComparison.Ordinal)
            .Replace("EMPTY", list ? "new List<int>()" : "Array.Empty<int>()", StringComparison.Ordinal)
            .Replace("CHANGE", list ? "if (a.Count < 9) a.Add(x)" : "a[^1] += x", StringComparison.Ordinal);
        return list
            ? source.Replace("ROOT<", "List<", StringComparison.Ordinal)
            : source.Replace("ROOT<int>", "int[]", StringComparison.Ordinal)
                .Replace("ROOT<T>", "T[]", StringComparison.Ordinal);
    }

    private static string Links(string layout)
    {
        var chain = new StringBuilder();
        var mapped = false;
        foreach (var link in layout)
        {
            chain.Append(link switch
            {
                'W' => mapped ? ".Where(p)" : ".Where(w)",
                'S' => mapped ? ".Select(m)" : ".Select(s)",
                'K' => ".Skip(1)",
                _ => ".Take(4)",
            });
            mapped |= link == 'S';
        }

        return chain.ToString();
    }
}
