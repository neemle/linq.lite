namespace LinqLite.Oracle;

internal static class Support
{
    public static string Source =>
        Head + Typed + Rows + SpelledSupport.Members + Tail + Types + SpelledSupport.Types;

    private const string Head = """
        internal static class Trace
        {
            private static readonly List<string> Calls = [];

            private static int? predicateThrowsOn;

            private static int? selectorThrowsOn;

            private static int? terminalThrowsAt;

            private static int? terminalDecidesAt;

            private static bool whereAccepts;

            private static int terminalCalls;

            public static int Round;

            public static void Reset(
                int? predicateThrowsOn = null,
                int? selectorThrowsOn = null,
                int? terminalThrowsAt = null,
                int? terminalDecidesAt = null,
                bool whereAccepts = false)
            {
                Calls.Clear();
                Round = 0;
                terminalCalls = 0;
                Trace.predicateThrowsOn = predicateThrowsOn;
                Trace.selectorThrowsOn = selectorThrowsOn;
                Trace.terminalThrowsAt = terminalThrowsAt;
                Trace.terminalDecidesAt = terminalDecidesAt;
                Trace.whereAccepts = whereAccepts;
            }

            public static void Rearm() => terminalCalls = 0;

            public static void Disarm()
            {
                predicateThrowsOn = null;
                selectorThrowsOn = null;
                terminalThrowsAt = null;
                terminalDecidesAt = null;
                whereAccepts = false;
            }

            public static int[]? NullArray() => null;

            public static List<int>? NullList() => null;

            public static T[]? NullArrayOf<T>() => null;

            public static List<T>? NullListOf<T>() => null;

            public static bool Pred(string tag, int x, bool answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return x == predicateThrowsOn ? throw new InvalidOperationException() : whereAccepts || answer;
            }

            public static bool PredT(string tag, int x, bool answer, bool? decisive)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return Terminal(x, answer, decisive);
            }

            public static bool PredKT(string tag, string shown, int key, bool answer, bool? decisive)
            {
                Calls.Add(tag + "(" + shown + ")");
                return Terminal(key, answer, decisive);
            }

            public static T Fold<T>(string tag, string shown, T answer)
            {
                Calls.Add(tag + "(" + shown + ")");
                terminalCalls++;
                return terminalCalls == terminalThrowsAt ? throw new InvalidOperationException() : answer;
            }

            private static bool Terminal(int key, bool answer, bool? decisive)
            {
                terminalCalls++;
                var armed = key == predicateThrowsOn || terminalCalls == terminalThrowsAt;
                if (armed) throw new InvalidOperationException();
                if (decisive is null || terminalDecidesAt is null) return answer;
                return terminalCalls == terminalDecidesAt ? decisive.Value : !decisive.Value;
            }

            public static int Map(string tag, int x, int answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return x == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static bool PredI(string tag, int x, int i, bool answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}@{i}({x})"));
                return x == predicateThrowsOn ? throw new InvalidOperationException() : whereAccepts || answer;
            }

            public static int MapI(string tag, int x, int i, int answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}@{i}({x})"));
                return x == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static bool PredKI(string tag, string shown, int key, int i, bool answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}@{i}({shown})"));
                return key == predicateThrowsOn ? throw new InvalidOperationException() : whereAccepts || answer;
            }

            public static TOut MapKI<TOut>(string tag, string shown, int key, int i, TOut answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}@{i}({shown})"));
                return key == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static bool PredK(string tag, string shown, int key, bool answer)
            {
                Calls.Add(tag + "(" + shown + ")");
                return key == predicateThrowsOn ? throw new InvalidOperationException() : whereAccepts || answer;
            }

            public static TOut MapK<TOut>(string tag, string shown, int key, TOut answer)
            {
                Calls.Add(tag + "(" + shown + ")");
                return key == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static Range Cut(int code) => End(code / 100)..End(code % 100);

            private static Index End(int part) => new(part % 50 == 49 ? int.MaxValue : part % 50, part >= 50);

            public static int Touch<T>(T value) => 0;

            public static T Pick<T>(bool condition, T value) => value;

            public static void Equality(string kind) => Calls.Add(kind);

            public static void Flip<T>(T[]? source)
            {
                if (source is not null)
                {
                    Array.Reverse(source);
                }
            }

            public static void Flip<T>(List<T>? source) => source?.Reverse();

            public static string Show(int value) => FormattableString.Invariant($"{value}");

            public static string Show(bool value) => value ? "true" : "false";

            public static string Show(List<int> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(int[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

            public static string Show(HashSet<int> value) => Show(new List<int>(value));

            public static string Show(Dictionary<int, int> value)
            {
                var shown = new List<string>();
                foreach (var pair in value)
                {
                    shown.Add(Show(pair.Key) + ":" + Show(pair.Value));
                }

                return "{" + string.Join(",", shown) + "}";
            }

            public static int Key(int value) => value;

            public static int Total(IEnumerable<int> values)
            {
                var total = 0;
                foreach (var value in values)
                {
                    total = total * 7 + value;
                }

                return total;
            }

            public static string Snapshot<T>(IEnumerable<T>? source) =>
                source is null ? string.Empty : string.Join(",", source);

            public static string Guard<T>(IEnumerable<T>? source, object? result, string before) =>
                (ReferenceEquals(source, result) ? "!aliased" : string.Empty)
                + (Snapshot(source) == before ? string.Empty : "!source-changed");

            public static string Failure(Exception e) =>
                "!" + e.GetType().FullName
                    + (e is ArgumentException { ParamName: { } name } ? "(" + name + ")" : string.Empty);

            public static string Record(string id, string outcome) =>
                id + "\t" + outcome + "\t" + string.Join(" ", Calls);

        """;

    private const string Typed = """
            public static string Show(string? value) => value is null ? "null" : "\"" + value + "\"";

            public static int Key(string value) =>
                value is null ? 0 : int.Parse(value.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture);

            public static string Show(HashSet<string> value) => Show(new List<string>(value));

            public static string Show(HashSet<Box> value) => Show(new List<Box>(value));

            public static string Show(HashSet<int?> value) => Show(new List<int?>(value));

            public static string Show(HashSet<Tracked> value) => Show(new List<Tracked>(value));

            public static string Show(Dictionary<int, string> value)
            {
                var shown = new List<string>();
                foreach (var pair in value)
                {
                    shown.Add(Show(pair.Key) + ":" + Show(pair.Value));
                }

                return "{" + string.Join(",", shown) + "}";
            }

            public static string Show(Dictionary<int, Box> value)
            {
                var shown = new List<string>();
                foreach (var pair in value)
                {
                    shown.Add(Show(pair.Key) + ":" + Show(pair.Value));
                }

                return "{" + string.Join(",", shown) + "}";
            }

            public static string Show(Dictionary<int, int?> value)
            {
                var shown = new List<string>();
                foreach (var pair in value)
                {
                    shown.Add(Show(pair.Key) + ":" + Show(pair.Value));
                }

                return "{" + string.Join(",", shown) + "}";
            }

            public static string Show(Dictionary<int, Tracked> value)
            {
                var shown = new List<string>();
                foreach (var pair in value)
                {
                    shown.Add(Show(pair.Key) + ":" + Show(pair.Value));
                }

                return "{" + string.Join(",", shown) + "}";
            }

            public static string MakeString(int number) =>
                number == 0 ? null! : "s" + FormattableString.Invariant($"{number}");

            public static string Show(List<string> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(string[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

            public static string Show(Box? value) =>
                value is null ? "null" : FormattableString.Invariant($"Box{value.Number}");

            public static int Key(Box value) => value is null ? 0 : value.Number;

            public static Box MakeBox(int number) => number == 0 ? null! : new Box(number);

            public static string Show(List<Box> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(Box[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

            public static string Show(int? value) => value is null ? "null" : FormattableString.Invariant($"{value}");

            public static int Key(int? value) => value ?? 0;

            public static int? MakeNullable(int number) => number == 0 ? null : number;

            public static string Show(List<int?> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(int?[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

            public static string Show(Tracked value) => FormattableString.Invariant($"Tracked{value.Number}");

            public static int Key(Tracked value) => value.Number;

            public static Tracked MakeTracked(int number) => new(number);

            public static string Show(List<Tracked> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(Tracked[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

        """;

    private const string Rows = """
            private static Func<string>? kept;

            public static Row<TSource> Row<TSource>(
                string id,
                TSource source,
                int? predicateThrowsOn = null,
                int? selectorThrowsOn = null,
                NullArg nulls = NullArg.None,
                int? terminalThrowsAt = null,
                int? terminalDecidesAt = null,
                bool whereAccepts = false,
                int[][]? counts = null) =>
                new(
                    id,
                    source,
                    predicateThrowsOn,
                    selectorThrowsOn,
                    nulls,
                    terminalThrowsAt,
                    terminalDecidesAt,
                    whereAccepts,
                    counts);

            public static Row<TSource> Row<TSource>(
                string shape,
                string entry,
                TSource source,
                int? predicateThrowsOn = null,
                int? selectorThrowsOn = null,
                NullArg nulls = NullArg.None,
                int? terminalThrowsAt = null,
                int? terminalDecidesAt = null,
                bool whereAccepts = false,
                int[][]? counts = null) =>
                Row(
                    shape + "." + entry,
                    source,
                    predicateThrowsOn,
                    selectorThrowsOn,
                    nulls,
                    terminalThrowsAt,
                    terminalDecidesAt,
                    whereAccepts,
                    counts);

            public static int[][] Product(params int[][] slots)
            {
                var total = 1;
                foreach (var values in slots)
                {
                    total *= values.Length;
                }

                var tuples = new int[total][];
                for (var row = 0; row < total; row++)
                {
                    var tuple = tuples[row] = new int[slots.Length];
                    for (int slot = slots.Length - 1, rest = row; slot >= 0; slot--)
                    {
                        tuple[slot] = slots[slot][rest % slots[slot].Length];
                        rest /= slots[slot].Length;
                    }
                }

                return tuples;
            }

            public static TDelegate Nulled<TDelegate>(bool isNull, TDelegate lambda)
                where TDelegate : class => isNull ? null! : lambda;

            public static void Keep(Func<string> show) => kept = show;

            public static T Held<T>(IReadOnlyList<T>? source) => source is { Count: > 0 } ? source[0] : default!;

            public static T[]? Copy<T>(T[]? source) => (T[]?)source?.Clone();

            public static List<T>? Copy<T>(List<T>? source) => source is null ? null : new List<T>(source);

            public static string[] Both<TSource>(Func<Row<TSource>[]> rows, Func<Row<TSource>, string> site)
            {
                var forward = Pass(rows(), site, false);
                var backward = Pass(rows(), site, true);
                var records = new string[forward.Length];
                for (var index = 0; index < records.Length; index++)
                {
                    var same = forward[index].Record == backward[index].Record
                        && forward[index].Shown == backward[index].Shown
                        && Held(forward[index])
                        && Held(backward[index]);
                    records[index] = same ? forward[index].Record : Mark(forward[index].Record);
                }

                return records;
            }

            private static Outcome[] Pass<TSource>(Row<TSource>[] rows, Func<Row<TSource>, string> site, bool reverse)
            {
                var outcomes = new Outcome[rows.Length];
                for (var step = 0; step < rows.Length; step++)
                {
                    var index = reverse ? rows.Length - 1 - step : step;
                    kept = null;
                    var record = site(rows[index]);
                    outcomes[index] = new Outcome(record, kept, kept?.Invoke());
                }

                return outcomes;
            }

            private static bool Held(Outcome outcome) => outcome.Keep is null || outcome.Keep() == outcome.Shown;

            private static string Mark(string record) =>
                record.Insert(record.IndexOf('\t', record.IndexOf('\t') + 1), "!order");

        """;

    private const string Tail = """
        }

        """;

    private const string Types = """

        internal enum NullArg
        {
            None,
            Where,
            Select,
            Terminal,
            Result,
        }

        internal sealed record Row<TSource>(
            string Id,
            TSource Source,
            int? PredicateThrowsOn,
            int? SelectorThrowsOn,
            NullArg Nulls,
            int? TerminalThrowsAt,
            int? TerminalDecidesAt,
            bool WhereAccepts,
            int[][]? Counts)
        {
            public bool NullsWhere => Nulls == NullArg.Where;

            public bool NullsSelect => Nulls == NullArg.Select;

            public bool NullsTerminal => Nulls == NullArg.Terminal;

            public bool NullsResult => Nulls == NullArg.Result;
        }

        internal sealed record Outcome(string Record, Func<string>? Keep, string? Shown);

        internal sealed class Box
        {
            public Box(int number)
            {
                Number = number;
            }

            public int Number { get; }
        }

        internal readonly struct Tracked : IEquatable<Tracked>
        {
            public Tracked(int number)
            {
                Number = number;
            }

            public int Number { get; }

            public bool Equals(Tracked other)
            {
                Trace.Equality("Eq");
                return Number == other.Number;
            }

            public override bool Equals(object? obj)
            {
                Trace.Equality("EqObject");
                return obj is Tracked other && Number == other.Number;
            }

            public override int GetHashCode()
            {
                Trace.Equality("Hash");
                return Number;
            }
        }
        """;
}
