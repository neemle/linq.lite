using System.Text;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class CollectionPrograms
{
    private const string Header = "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Collections.Immutable;\nusing System.Linq;\nusing System.Text;\n\n";

    private const string Links = "WSXYKTZ";

    // Append, Prepend, a Concat of an array and a Concat of a sequence: each only over the bare root.
    private const string Wrappers = "APCD";

    // A bare collection has these of its own; a type argument makes the call System.Linq's.
    private static readonly TerminalKind[] Instance = [TerminalKind.Contains, TerminalKind.ToArray];

    private const string Runtime = """
        static class H
        {
            private static readonly StringBuilder trace = new();
            private static Action? change;
            private static int changeAt;
            private static int calls;

            public static void Site<TRoot>(
                string label,
                Func<TRoot>[] makers,
                Action<TRoot>[] changes,
                Func<TRoot, string> run)
            {
                for (var maker = 0; maker < makers.Length; maker++)
                {
                    var name = label + " " + maker;
                    var last = Once(name, makers[maker](), null, 0, run);
                    foreach (var at in new[] { 1, 2, last }.Where(at => at > 0 && at <= last).Distinct())
                        for (var kind = 0; kind < changes.Length; kind++)
                            Once(name + "." + at + "." + kind, makers[maker](), changes[kind], at, run);
                }
            }

            public static bool W<T>(int lambda, T x) => Enter(lambda, x) % 10 >= 2;

            public static bool P<T>(int lambda, T x) => Enter(lambda, x) % 10 >= 3;

            public static int S<T>(int lambda, T x) => Enter(lambda, x) + 10;

            public static T F<T>(int lambda, T total, T x) => Enter(lambda, x) % 2 == 0 ? total : x;

            public static int G<T>(int lambda, int total, T x) => (total * 3 + Enter(lambda, x)) % 1009;

            public static int R(int lambda, int total) => Enter(lambda, total) + 1000;

            public static string Show<T>(T[] value) => "[" + string.Join(",", value) + "]"
                + (value.Length == 0 ? ReferenceEquals(value, Array.Empty<T>()) : "");

            public static string Show<T>(List<T> value) => "[" + string.Join(",", value) + "]#" + value.Capacity;

            public static string Show(object? value) => value?.ToString() ?? "null";

            public static IEnumerable<T> Sequence<T>(params T[] values)
            {
                Write("other<", 0);
                try
                {
                    foreach (var value in values) yield return value;
                }
                finally
                {
                    Write(">other", 0);
                }
            }

            public static T Write<T>(string text, T value)
            {
                trace.Append(' ').Append(text);
                return value;
            }

            public static IEnumerator<T> Walk<T>(string name, IEnumerable<T> values)
            {
                Write(name + "<", 0);
                try
                {
                    foreach (var value in values) yield return value;
                }
                finally
                {
                    Write(">" + name, 0);
                }
            }

            private static int Enter<T>(int lambda, T x)
            {
                var value = x switch
                {
                    null => 0,
                    char letter => letter - 'a',
                    DictionaryEntry entry => (int)entry.Key,
                    KeyValuePair<int, int> pair => pair.Key,
                    _ => (int)(object)x,
                };
                Write(lambda + ":" + value, 0);
                if (++calls == changeAt) change!();
                return value;
            }

            private static int Once<TRoot>(
                string label,
                TRoot root,
                Action<TRoot>? changing,
                int at,
                Func<TRoot, string> run)
            {
                trace.Clear();
                calls = 0;
                changeAt = at;
                change = () => changing!(root);
                string outcome;
                try { outcome = "= " + run(root); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + ":" + trace + " " + outcome);
                return calls;
            }
        }
        """;

    private const int PartSize = 240;

    // As the oracle writes its roots: every sequence of up to three links, and of four and five of Where and Select.
    private static IEnumerable<string> Chains() =>
    [
        .. Enumerable.Range(0, 4).SelectMany(length => Sequences(Links, length)),
        .. Enumerable.Range(4, 2).SelectMany(length => Sequences("WS", length)),
        .. Sequences(Wrappers, 1),
    ];

    private static IEnumerable<string> Sequences(string links, int length) => Enumerable.Range(0, length)
        .Aggregate<int, IEnumerable<string>>([string.Empty], (chains, _) =>
            [.. from chain in chains from link in links select chain + link]);

    public static int Parts(CollectionCase root) => (Sites(root).Count + PartSize - 1) / PartSize;

    public static IReadOnlyList<(string Chain, TerminalKind Kind)> Part(CollectionCase root, int part) =>
        [.. Sites(root).Skip(part * PartSize).Take(PartSize)];

    private static List<(string Chain, TerminalKind Kind)> Sites(CollectionCase root) =>
    [
        .. from chain in Chains()
           from kind in TerminalForms.Tabled
           where IsWritten(root, chain, kind)
           select (chain, kind),
    ];

    // Skip(3) (J), Skip(8) (N), Take(7) (U) and Take(20) (M): bounds that fall inside a source of 9, 17 or 40.
    private static readonly string[] Windows = ["JU", "UJ", "NU", "MN", "JUK", "JUW", "WJU", "SJU", "JUS", "XJU"];

    private static readonly Dictionary<char, string> Cuts = new()
    {
        ['J'] = ".Skip(3)",
        ['K'] = ".Skip(1)",
        ['N'] = ".Skip(8)",
        ['T'] = ".Take(2)",
        ['U'] = ".Take(7)",
        ['M'] = ".Take(20)",
    };

    private static readonly Dictionary<char, OperatorKind> LinkOperators = new()
    {
        ['W'] = OperatorKind.Where,
        ['S'] = OperatorKind.Select,
        ['X'] = OperatorKind.WhereIndexed,
        ['Y'] = OperatorKind.SelectIndexed,
        ['T'] = OperatorKind.Take,
        ['U'] = OperatorKind.Take,
        ['M'] = OperatorKind.Take,
        ['A'] = OperatorKind.Append,
        ['P'] = OperatorKind.Prepend,
        ['C'] = OperatorKind.Concat,
        ['D'] = OperatorKind.Concat,
    };

    public static IReadOnlyList<(string Chain, TerminalKind Kind)> Windowed(CollectionCase root) =>
        Chosen(root, Windows);

    public static IReadOnlyList<(string Chain, TerminalKind Kind)> Chosen(CollectionCase root, string[] chains) =>
    [
        .. from chain in chains
           from kind in TerminalForms.Tabled
           where IsWritten(root, chain, kind)
           select (chain, kind),
    ];

    public static string Source(CollectionCase root, IReadOnlyList<(string Chain, TerminalKind Kind)> sites)
    {
        var text = new StringBuilder(Header);
        text.Append("Func<" + root.Type + ">[] makers = [" + string.Join(", ", root.Makers) + "];\n");
        text.Append("Action<" + root.Type + ">[] changes = [" + string.Join(", ", root.Changes) + "];\n");
        foreach (var (chain, kind) in sites)
        {
            text.Append("H.Site(\"" + chain + "." + kind + "\", makers, changes, a => H.Show("
                + Expression("a", root, chain, kind) + "));\n");
        }

        return text.Append('\n').Append(Runtime).Append('\n').Append(root.Declarations).Append('\n').ToString();
    }

    public static string Expression(string receiver, CollectionCase root, string chain, TerminalKind kind)
    {
        var text = new StringBuilder(receiver);
        if (root.Opening is { } opening)
        {
            text.Append("." + opening.Method + "<" + root.Element + ">()");
        }

        for (var link = 0; link < chain.Length; link++)
        {
            text.Append(Link(root, chain[link], link));
        }

        var argument = Argument(
            kind, chain.Length, Mapped(chain) ? "13" : root.Probe, Mapped(chain) ? "int" : root.Element);
        var bound = chain.Length == 0 && Instance.Contains(kind) ? "<" + root.Element + ">" : string.Empty;
        return text + "." + TerminalForms.Method(kind) + bound + "(" + argument + ")";
    }

    private static string Link(CollectionCase root, char letter, int link) => letter switch
    {
        'W' => ".Where(x => H.W(" + link + ", x))",
        'S' => ".Select(x => H.S(" + link + ", x))",
        'X' => ".Where((x, i) => H.W(" + link + ", x))",
        'Y' => ".Select((x, i) => H.S(" + link + ", x))",
        'A' or 'P' or 'C' or 'D' => Added(root, letter),
        _ => Cuts.GetValueOrDefault(letter, ".Skip(0)"),
    };

    private static string Added(CollectionCase root, char letter) => letter switch
    {
        'A' => ".Append(" + root.Probe + ")",
        'P' => ".Prepend(" + root.Probe + ")",
        'C' => ".Concat(new " + root.Element + "[] { " + root.Probe + " })",
        _ => ".Concat(H.Sequence(" + root.Probe + ", " + root.Probe + "))",
    };

    private static bool IsWritten(CollectionCase root, string chain, TerminalKind kind)
    {
        if (root.Opening?.FailingLink(Operators(chain), kind) is not null || IsSearched(chain, kind))
        {
            return false;
        }

        if (TerminalForms.OverInt(kind) && root.Element != "int" && !Mapped(chain))
        {
            return false;
        }

        if (chain.Length == 0)
        {
            return IsBare(root, kind);
        }

        return new[] { RootKind.Collection, RootKind.Listed, RootKind.Array, RootKind.List }
            .All(kindOfRoot => UnitTable.Fold(kindOfRoot, Operators(chain), kind).Accepted);
    }

    // Such an operand searches itself before Any and Last are answered: that chain stays System.Linq's.
    private static bool IsSearched(string chain, TerminalKind kind) =>
        chain == "D" && kind is TerminalKind.Any or TerminalKind.Last or TerminalKind.LastOrDefault;

    private static bool IsBare(CollectionCase root, TerminalKind kind)
    {
        if ((root.Bare is { } bare && !bare.Contains(kind)) || BindsToSpan(root, kind))
        {
            return false;
        }

        var terminal = new Terminal(kind, string.Empty, new Location(1, string.Empty, string.Empty), []);
        return BareTerminal.Answers(
            new ChainPlan(RootKind.Collection, root.Element, [], terminal, [], root.Sample, root.Opening));
    }

    private static bool BindsToSpan(CollectionCase root, TerminalKind kind) =>
        root.Type == "string" && kind == TerminalKind.Contains;

    private static bool Mapped(string chain) => chain.Contains('S') || chain.Contains('Y');

    private static OperatorKind[] Operators(string chain) =>
        [.. chain.Select(link => LinkOperators.GetValueOrDefault(link, OperatorKind.Skip))];

    private static string Argument(TerminalKind kind, int lambda, string probe, string element) =>
        TerminalForms.Argument(kind) switch
        {
            TerminalArgumentForm.Predicate => "x => H.P(" + lambda + ", x)",
            TerminalArgumentForm.Index => "1",
            TerminalArgumentForm.Value => probe,
            TerminalArgumentForm.Fold => "(t, x) => H.F(" + lambda + ", t, x)",
            TerminalArgumentForm.SeededFold => "100, (t, x) => H.G(" + lambda + ", t, x)",
            TerminalArgumentForm.SelectedFold =>
                "100, (t, x) => H.G(" + lambda + ", t, x), t => H.R(" + (lambda + 1) + ", t)",
            TerminalArgumentForm.KeySelector => "x => H.S(" + lambda + ", x)",
            TerminalArgumentForm.ElementSelectors => "x => H.S(" + lambda + ", x), x => x",
            TerminalArgumentForm.Second => "new " + element + "[] { " + probe + " }",
            _ => string.Empty,
        };
}
