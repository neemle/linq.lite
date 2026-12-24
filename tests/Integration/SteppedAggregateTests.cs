using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// The seeded Aggregate forms over an accumulator of a type parameter behind a Select (LINQ-354) answer as System.Linq
// does: result and identity, exception type and ParamName, the lambdas called and their order, over arrays and lists,
// with one carrier and with several, empty, changed by a lambda, after a throw and nested in their own lambda.
public sealed class SteppedAggregateTests
{
    private static readonly string[] Layouts = ["S", "WS", "SW", "SS", "SWS", "SWWW", "WWWWS", "WSWSW"];

    private static readonly (string Type, string Ints, string Strings)[] Roots =
    [
        ("{0}[]", "new[] { 1, 2, 3, 4, 5 }", "new[] { \"a\", \"bb\", \"ccc\", \"dddd\" }"),
        ("List<{0}>", "new List<int> { 1, 2, 3, 4, 5 }", "new List<string> { \"a\", \"bb\", \"ccc\", \"dddd\" }"),
    ];

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<int, bool> w = x => { Log.Add("w", x); return x != 2; };
        Func<int, int> s = x => { Log.Add("s", x); return x * 10; };
        Func<int, bool> p = x => { Log.Add("p", x); return x % 3 != 0; };
        Func<int, int> m = x => { Log.Add("m", x); return x + 1; };
        Func<int, bool> none = x => { Log.Add("n", x); return false; };
        Func<string, bool> tw = x => { Log.Add("w", x.Length); return x.Length != 2; };
        Func<string, int> ts = x => { Log.Add("s", x.Length); return x.Length; };
        Func<long, int, long> f = (t, x) => { Log.Add("f", x); return t * 31 + x; };
        Func<long, string> r = t => { Log.Add("r", 0); return "<" + t + ">"; };
        Func<List<int>, int, List<int>> add = (all, x) => { all.Add(x); return all; };
        Func<List<int>, List<int>> same = all => all;
        Func<int, bool> wBoom = x => Log.Hit() == 2 ? throw new InvalidOperationException() : true;
        Func<int, int> sBoom = x => Log.Hit() == 2 ? throw new InvalidOperationException() : x;
        Func<long, int, long> fBoom = (t, x) => Log.Hit() == 2 ? throw new InvalidOperationException() : t + x;
        Func<long, string> rBoom = t => throw new InvalidOperationException();

        long Seed(long value)
        {
            Log.Add("seed", 0);
            return value;
        }

        void Show(Func<string> go)
        {
            Log.Reset();
            try { Console.WriteLine(go() + " " + Log.Text); }
            catch (ArgumentNullException e) { Console.WriteLine("null " + e.ParamName + " " + Log.Text); }
            catch (InvalidOperationException) { Console.WriteLine("invalid " + Log.Text); }
        }

        @CALLS@
        static class Log
        {
            public static string Text = "";
            public static int Depth;
            private static int s_hits;

            public static void Add(string tag, int value) => Text += tag + value + ";";

            public static int Hit() => ++s_hits;

            public static void Reset()
            {
                Text = "";
                Depth = 0;
                s_hits = 0;
            }
        }

        static class Sites
        {
        @METHODS@}
        """;

    [Fact]
    public void EverySteppedSiteIsInterceptedAndAnswersAsSystemLinq()
    {
        var (source, links, methods) = Source();

        var result = Parity.Intercepted(source);

        Assert.Equal(links, Parity.InterceptorCount(result));
        var stepped = result.GeneratedSources.Count(text => text.Contains("IStepped<", StringComparison.Ordinal));
        Assert.Equal(methods, stepped);
    }

    private static (string Source, int Links, int Methods) Source()
    {
        var methods = new StringBuilder();
        var calls = new StringBuilder();
        var links = 0;
        var index = 0;
        foreach (var layout in Layouts)
        {
            foreach (var root in Roots)
            {
                foreach (var selects in new[] { false, true })
                {
                    var name = "Sites.N" + index;
                    methods.Append(Method(index++, layout, root.Type, selects));
                    calls.Append(Calls(name, root, selects));
                    links += layout.Length + 1;
                }
            }
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@METHODS@", methods.ToString(), StringComparison.Ordinal);
        return (source, links, index);
    }

    private static string Method(int index, string layout, string root, bool selects)
    {
        var chain = new StringBuilder("a");
        var mapped = false;
        foreach (var link in layout)
        {
            var stage = link == 'W' ? ".Where(" + (mapped ? "p" : "w") : ".Select(" + (mapped ? "m" : "s");
            chain.Append(stage).Append(')');
            mapped |= link == 'S';
        }

        var result = selects ? "TResult" : "TAcc";
        var generics = selects ? "<T, TAcc, TResult>" : "<T, TAcc>";
        var passed = selects ? "seed, f, r" : "seed, f";
        var parameters = string.Format(CultureInfo.InvariantCulture, root, "T")
            + " a, Func<T, bool> w, Func<T, int> s, Func<int, bool> p, Func<int, int> m, TAcc seed,"
            + " Func<TAcc, int, TAcc> f" + (selects ? ", Func<TAcc, TResult> r" : string.Empty);
        return "    public static " + result + " N" + index + generics + "(\n        " + parameters + ") =>\n        "
            + chain + ".Aggregate(" + passed + ");\n";
    }

    // A list changed by a lambda throws, at the last element too; an array changed by a lambda is read as it is then.
    private static string Calls(string name, (string Type, string Ints, string Strings) root, bool selects)
    {
        var list = root.Type.StartsWith("List", StringComparison.Ordinal);
        var type = string.Format(CultureInfo.InvariantCulture, root.Type, "int");
        var empty = list ? "new List<int>()" : "new int[0]";
        var change = list ? "a.Add(x)" : "a[a.Length - 1] += x";
        string Call(string a, string stages, string seed, string func, string selector)
        {
            var last = selects ? ", " + selector : string.Empty;
            return name + "(" + a + ", " + stages + ", " + seed + ", " + func + last + ")";
        }

        string Shown(string call) => "Show(() => " + call + ".ToString()!);\n";
        string Plain(string a, string stages = "w, s, p, m", string func = "f", string selector = "r") =>
            Shown(Call(a, stages, "Seed(7L)", func, selector));
        string Held(string a) => "Show(() => { var held = new List<int>(); return object.ReferenceEquals("
            + Call(a, "w, s, p, m", "held", "add", "same") + ", held) + \" \" + string.Join(\",\", held); });\n";
        string Changed(string stages, string func) => "Show(() => { var a = " + root.Ints + "; return "
            + Call("a", stages, "Seed(7L)", func, "r") + ".ToString()!; });\n";

        var noStage = "default(Func<long, string>)!";
        return string.Concat(
            Plain(root.Ints),
            Plain(root.Strings, "tw, ts, p, m"),
            Held(root.Ints),
            Held(empty),
            Plain(empty),
            Plain(root.Ints, "none, s, none, m"),
            Plain("(" + type + ")null!"),
            Plain(root.Ints, "null!, s, p, m"),
            Plain(root.Ints, "w, null!, p, m"),
            Plain(root.Ints, "w, s, null!, m"),
            Plain(root.Ints, "w, s, p, null!"),
            Plain(root.Ints, func: "null!"),
            Plain(empty, func: "null!"),
            Plain(root.Ints, selector: noStage),
            Plain(empty, selector: noStage),
            Plain(root.Ints, func: "fBoom"),
            Plain(root.Ints),
            Plain(root.Ints, "w, sBoom, p, sBoom"),
            Plain(root.Ints, "wBoom, s, p, m"),
            Plain(root.Ints, selector: "rBoom"),
            Plain(root.Ints),
            Changed("w, s, p, m", "(t, x) => { " + change + "; return t + x; }"),
            Changed("w, x => { if (x == 5) " + (list ? "a.Add(9)" : "a[0] = 9") + "; return x; }, p, m", "f"),
            Plain(
                root.Ints,
                func: "(t, x) => t * 3 + x + (Log.Depth++ == 0 ? "
                    + Call(root.Ints, "w, s, p, m", "1L", "f", "r") + ".ToString()!.Length : 0)"),
            Plain(root.Ints));
    }
}
