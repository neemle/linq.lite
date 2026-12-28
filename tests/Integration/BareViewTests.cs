using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// A terminal straight on a list of string read as object gives what System.Linq gives, without a carrier.
public sealed class BareViewTests
{
    private const string Before = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var lists = new List<List<string>>
        {
            new List<string>(), new List<string> { "a" }, new List<string> { "a", "bb", "ccc" },
            new Derived { "a", "bb" }, new Own { "a" }, null!,
        };
        var seen = 0;
        foreach (var l in lists)
        {

        """;

    private const string After = """
        }

        Console.WriteLine(seen);

        static class T
        {
            public static void Show(Func<object?> call)
            {
                string text;
                try { text = Text(call()); }
                catch (Exception e) { text = e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(text);
            }

            private static string Text(object? value) =>
                value is not System.Collections.IEnumerable items || value is string
                    ? value?.ToString() ?? "null"
                    : value.GetType() + " " + value.GetType().GetProperty("Capacity")?.GetValue(value) + "["
                        + Joined(items) + "]";

            // No LINQ here: the report lists the calls under test only.
            private static string Joined(System.Collections.IEnumerable items)
            {
                var held = new List<object?>();
                foreach (var item in items) held.Add(item);
                return string.Join(";", held);
            }
        }

        class Derived : List<string>;

        class Own : List<string>, IEnumerable<string>
        {
            IEnumerator<string> IEnumerable<string>.GetEnumerator()
            {
                yield return "own";
                yield return "owner";
            }
        }
        """;

    private static readonly TerminalKind[] Kinds =
        [.. TerminalForms.Tabled.Where(kind => !TerminalForms.OverInt(kind) && !TerminalForms.Builds(kind))];

    [Fact]
    public void EveryTerminalOverABareListOfADerivedElementIsIntercepted()
    {
        var source = Before
            + string.Concat(Kinds.Select(kind => "T.Show(() => l." + TerminalForms.Method(kind) + Spelled(kind)
                + ");\n"))
            + """
            T.Show(() => l.Count<object>((Func<object, bool>)null!));
            T.Show(() => l.First<object>(x => { seen++; l.Add("z"); return false; }));

            """
            + After;

        ContinuedTerminalRun.Intercepted(
            source,
            [.. Kinds.Select(TerminalForms.Method), "Count", "First"]);
    }

    [Theory]
    [InlineData("l.ToHashSet<object>().Count")]
    [InlineData("l.ToDictionary<object, object>(x => x).Count")]
    [InlineData("l.ElementAt<object>(^1)")]
    [InlineData("l.SequenceEqual<object>(l)")]
    public void ATerminalThatBuildsOrCountsFromTheEndOverSuchAListStaysOnSystemLinq(string call) => Parity.Untouched(
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + "var l = new List<string> { \"a\", \"bb\" };\nConsole.WriteLine(" + call + ");\n");

    private static string Spelled(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => "<object>(x => { seen++; return x.ToString()!.Length > 1; })",
        TerminalArgumentForm.Index => "<object>(1)",
        TerminalArgumentForm.Value => "<object>((object)\"bb\")",
        TerminalArgumentForm.Fold => "<object>((t, x) => { seen++; return x; })",
        TerminalArgumentForm.SeededFold => "<object, int>(0, (n, x) => n + 1)",
        TerminalArgumentForm.SelectedFold => "<object, int, int>(0, (n, x) => n + 1, n => n * 2)",
        _ => "<object>()",
    };
}
