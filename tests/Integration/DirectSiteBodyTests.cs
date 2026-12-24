using System.Globalization;
using System.Text;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The kinds whose body is emitted once per site answer as System.Linq does: two sites of one shape, closed and
// generic, over arrays (one empty) and lists, with one carrier and with several, and again after a call that threw.
public sealed class DirectSiteBodyTests
{
    private static readonly Dictionary<TerminalArgumentForm, (string Good, string Failing)> Arguments = new()
    {
        { TerminalArgumentForm.Predicate, ("q", "null!") },
        { TerminalArgumentForm.Fold, ("f", "null!") },
        { TerminalArgumentForm.SeededFold, ("seed, f", "seed, null!") },
        { TerminalArgumentForm.SelectedFold, ("seed, f, r", "seed, f, default(Func<{0}, {0}>)!") },
    };

    private static readonly (string Chain, bool Open)[] Chains =
    [
        ("a.Where(w)", false),
        ("a.Select(s).Where(w)", false),
        ("a.Where(w).Where(w).Where(w).Select(s)", false),
        ("a.Skip(1)", false),
        ("a.Take(3).Where(w)", false),
        ("a.Select(s).Skip(1).Where(w).Select(s)", false),
        ("a.Where(w)", true),
        ("a.Where(w).Where(w).Where(w).Where(w)", true),
        ("a.Skip(1).Take(3)", true),
    ];

    private static readonly (string Root, string Full, string Empty)[] Roots =
    [
        ("{0}[]", "new[] { 1, 2, 3, 4, 5 }", "new int[0]"),
        ("List<{0}>", "new List<int> { 1, 2, 3, 4, 5 }", "new List<int>()"),
    ];

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var log = 0;
        Func<int, bool> w = x => { log = log * 31 + x; return x != 2; };
        Func<int, int> s = x => { log = log * 31 + x; return x + 1; };
        Func<int, bool> q = x => { log = log * 31 + x; return x > 3; };
        Func<int, int, int> f = (t, x) => { log = log * 31 + x; return t * 7 + x; };
        Func<int, int> r = t => { log = log * 31 + 1; return -t; };
        @CALLS@
        void Show(Func<object?> go)
        {
            log = 0;
            try { Console.WriteLine(go() + " " + log); }
            catch (ArgumentNullException e) { Console.WriteLine("null " + e.ParamName + " " + log); }
            catch (InvalidOperationException) { Console.WriteLine("invalid " + log); }
        }

        static class Sites
        {
        @METHODS@}
        """;

    [Fact]
    public void EverySiteOfAKindWithItsOwnBodyAnswersAsSystemLinqBeforeAndAfterAThrow()
    {
        var (source, links) = Source();

        var result = Parity.Intercepted(source);

        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    private static (string Source, int Links) Source()
    {
        var methods = new StringBuilder();
        var calls = new StringBuilder();
        var links = 0;
        var index = 0;
        var shapes =
            from kind in Enum.GetValues<TerminalKind>().Where(TerminalForms.OwnFrame)
            from chain in Chains
            from root in Roots
            select (kind, chain, root);
        foreach (var (kind, chain, root) in shapes)
        {
            var (good, failing) = Arguments[TerminalForms.Argument(kind)];
            foreach (var (name, argument) in new[] { ("One", good), ("Two", good), ("Bad", failing) })
            {
                var passed = argument.Replace("{0}", chain.Open ? "T" : "int", StringComparison.Ordinal);
                var expression = chain.Chain + "." + TerminalForms.Method(kind) + "(" + passed + ")";
                methods.Append(Method(name + index, chain.Open, root.Root, expression));
                links += Parity.Links(expression);
            }

            calls.Append(Calls(index++, root.Full) + Calls(index - 1, root.Empty));
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@METHODS@", methods.ToString(), StringComparison.Ordinal);
        return (source, links);
    }

    private static string Method(string name, bool open, string root, string expression)
    {
        var type = open ? "T" : "int";
        var parameters = string.Format(
            CultureInfo.InvariantCulture,
            "({0} a, Func<{1}, bool> w, Func<{1}, {1}> s, Func<{1}, bool> q, Func<{1}, {1}, {1}> f, "
                + "Func<{1}, {1}> r, {1} seed)",
            string.Format(CultureInfo.InvariantCulture, root, type),
            type);
        return "    public static object? " + name + (open ? "<T>" : string.Empty) + parameters + " => " + expression
            + ";\n";
    }

    private static string Calls(int index, string items) => string.Concat(new[] { "One", "Bad", "Two", "One" }.Select(
        name => "Show(() => Sites." + name + index + "(" + items + ", w, s, q, f, r, 10));\n"));
}
