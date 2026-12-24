using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One program per element type: every terminal over an array and over a list of it, behind a Where, a Select or a Skip.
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
                catch (ArgumentOutOfRangeException x) { Console.WriteLine(x.GetType().Name + " " + x.ParamName); }
            }

            private static string Text(object? value)
            {
                if (value is not System.Collections.IEnumerable items || value is string)
                {
                    return value?.ToString() ?? "null";
                }

                var text = value.GetType() + "[";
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
    ];

    private static readonly TerminalKind[] Kinds =
        [.. Enum.GetValues<TerminalKind>().Where(kind => !TerminalForms.OverInt(kind))];

    public static string[] Chains =>
    [
        .. Rows().Select(row => row.Link.Name + "." + TerminalForms.Method(row.Kind)),
        "Where.Select.Sum", "Append.ToList", "Concat.Count",
    ];

    public static string Source(string element, string first, string second, string declarations = "") => Usings
        + "var l = new List<" + element + "> { " + first + ", " + second + ", " + first + " };\nvar a = l.ToArray();\n"
        + string.Concat(Rows().Select(Statement))
        + "Show.Try(() => a.Where(e => Show.Seen(e)).Select(e => 2).Sum());\n"
        + "Show.Try(() => a.Append(l[0]).ToList());\n"
        + "Show.Try(() => l.Concat(a).Count());\n"
        + Show + "\n" + declarations;

    private static IEnumerable<(string Root, TerminalKind Kind, (string Call, string Name) Link)> Rows() =>
        new[] { "a", "l" }.SelectMany((root, shift) => Kinds.Select(
            (kind, index) => (root, kind, Links[(index + shift) % Links.Length])));

    private static string Statement((string Root, TerminalKind Kind, (string Call, string Name) Link) row) =>
        "Show.Try(() => " + row.Root + row.Link.Call + "." + TerminalForms.Method(row.Kind) + "("
        + Arguments(row.Kind) + "));\n";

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
