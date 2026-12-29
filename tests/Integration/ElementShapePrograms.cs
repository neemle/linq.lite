using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One program per element type: every terminal over an array and over a list of it, behind each kind of link.
internal static class ElementShapePrograms
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Show = """

        static class Show
        {
            public static bool Seen(object? value)
            {
                Console.WriteLine("seen " + Text(value));
                return true;
            }

            public static void Try(Func<object?> call)
            {
                try { Console.WriteLine(Text(call())); }
                catch (InvalidOperationException x) { Console.WriteLine(x.GetType().Name); }
                catch (ArgumentException x) { Console.WriteLine(x.GetType().Name + " " + x.ParamName); }
            }

            private static string Text(object? value)
            {
                if (value is not System.Collections.IEnumerable items || value is string)
                {
                    return value?.ToString() ?? "null";
                }

                var text = value.GetType() + " " + value.GetType().GetProperty("Capacity")?.GetValue(value) + "[";
                foreach (var item in items)
                {
                    text += Text(item) + ";";
                }

                return text + "]";
            }
        }
        """;

    private static readonly (string Call, string Name)[] Links =
    [
        (".Where(e => Show.Seen(e))", "Where"),
        (".Select(e => e)", "Select"),
        (".Skip(1)", "Skip"),
        (".Take(2)", "Take"),
    ];

    private static readonly TerminalKind[] Kinds =
        [.. TerminalForms.Tabled.Where(kind => !TerminalForms.OverInt(kind) && !TerminalForms.Builds(kind))];

    public static string[] Chains =>
    [
        .. Rows().Select(row => row.Link.Name + "." + TerminalForms.Method(row.Kind)),
        "Where.Select.Sum", "Append.ToList", "Concat.Count",
    ];

    public static string Source(string element, string first, string second, string declarations = "") => Usings
        + "var l = new List<" + element + "> { " + first + ", " + second + ", " + first + " };\nvar a = l.ToArray();\n"
        + string.Concat(Rows().Select(row => Statement(row)))
        + "Show.Try(() => a.Where(e => Show.Seen(e)).Select(e => 2).Sum());\n"
        + "Show.Try(() => a.Append(l[0]).ToList());\n"
        + "Show.Try(() => l.Concat(a).Count());\n"
        + Show + "\n" + declarations;

    public static string[] CovariantChains =>
    [
        .. Rows().Select(row => row.Link.Name + "." + TerminalForms.Method(row.Kind)),
        "Where.Count", "Select.Count", "Where.Count", "Where.Select.Sum", "Take.ToList", "Skip.Take.ToArray",
        "Append.ToList", "Prepend.Count", "Concat.ToList", "Concat.Count",
    ];

    // a is an array of the narrow type that every first link reads as the wide one, l a variable of the wide array.
    public static string Covariant(string narrow, string wide, string first, string second) => Usings
        + narrow + "[] a = { " + first + ", " + second + ", " + first + " };\n" + wide + "[] l = a;\n"
        + string.Concat(Rows().Select(row => Statement(row, row.Root == "a" ? wide : string.Empty)))
        + "a = null!;\nShow.Try(() => a.Where<" + wide + ">(e => Show.Seen(e)).Count());\na = (" + narrow + "[])l;\n"
        + "Show.Try(() => a.Select<" + wide + ", int>((Func<" + wide + ", int>)null!).Count());\n"
        + "Show.Try(() => a.Where<" + wide + ">(e => e.Equals(a[1]) ? throw new InvalidOperationException() : true)"
        + ".Count());\n"
        + "Show.Try(() => a.Where<" + wide + ">(e => Show.Seen(e)).Select(e => 2).Sum());\n"
        + "Show.Try(() => a.Take<" + wide + ">(2).ToList());\n"
        + "Show.Try(() => a.Skip<" + wide + ">(1).Take(1).ToArray());\n"
        + "Show.Try(() => a.Append<" + wide + ">(l[0]).ToList());\n"
        + "Show.Try(() => a.Prepend<" + wide + ">(l[0]).Count());\n"
        + "Show.Try(() => a.Concat<" + wide + ">(l).ToList());\n"
        + "Show.Try(() => l.Concat(a).Count());\n"
        + Show;

    private static IEnumerable<(string Root, TerminalKind Kind, (string Call, string Name) Link)> Rows() =>
        from root in new[] { "a", "l" }
        from link in Links
        from kind in Kinds
        select (root, kind, link);

    private static string Statement(
        (string Root, TerminalKind Kind, (string Call, string Name) Link) row,
        string read = "")
    {
        var types = read.Length == 0 ? string.Empty
            : row.Link.Name == "Select" ? "<" + read + ", " + read + ">"
            : "<" + read + ">";
        return "Show.Try(() => " + row.Root + row.Link.Call.Replace("(", types + "(", StringComparison.Ordinal)
            .Replace("Seen" + types, "Seen", StringComparison.Ordinal) + "." + TerminalForms.Method(row.Kind) + "("
            + Arguments(row.Kind) + "));\n";
    }

    private static string Arguments(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => "e => Show.Seen(e)",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => "l[1]",
        TerminalArgumentForm.Fold => "(t, e) => e",
        TerminalArgumentForm.SeededFold => "0, (n, e) => n + 1",
        TerminalArgumentForm.SelectedFold => "0, (n, e) => n + 1, n => n * 2",
        _ => string.Empty,
    };
}
