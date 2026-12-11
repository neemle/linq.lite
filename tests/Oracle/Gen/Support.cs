namespace LinqLite.Oracle;

internal static class Support
{
    public static string Source => Head + Typed + Tail + Types;

    private const string Head = """
        internal static class Trace
        {
            private static readonly List<string> Calls = [];

            private static int? predicateThrowsOn;

            private static int? selectorThrowsOn;

            public static int Round;

            public static void Reset(int? predicateThrowsOn = null, int? selectorThrowsOn = null)
            {
                Calls.Clear();
                Round = 0;
                Trace.predicateThrowsOn = predicateThrowsOn;
                Trace.selectorThrowsOn = selectorThrowsOn;
            }

            public static void Disarm()
            {
                predicateThrowsOn = null;
                selectorThrowsOn = null;
            }

            public static int[]? NullArray() => null;

            public static List<int>? NullList() => null;

            public static T[]? NullArrayOf<T>() => null;

            public static List<T>? NullListOf<T>() => null;

            public static bool Pred(string tag, int x, bool answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return x == predicateThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static int Map(string tag, int x, int answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return x == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static bool PredK(string tag, string shown, int key, bool answer)
            {
                Calls.Add(tag + "(" + shown + ")");
                return key == predicateThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static TOut MapK<TOut>(string tag, string shown, int key, TOut answer)
            {
                Calls.Add(tag + "(" + shown + ")");
                return key == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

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

            public static string Show(List<int> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(int[] value) => "[" + string.Join(",", Array.ConvertAll(value, Show)) + "]";

            public static int Key(int value) => value;

            public static string Snapshot<T>(IEnumerable<T>? source) =>
                source is null ? string.Empty : string.Join(",", source);

            public static string Guard<T>(IEnumerable<T>? source, object result, string before) =>
                (ReferenceEquals(source, result) ? "!aliased" : string.Empty)
                + (Snapshot(source) == before ? string.Empty : "!source-changed");

            public static string Failure(Exception e) =>
                "!" + e.GetType().FullName + (e is ArgumentException { ParamName: { } name } ? "(" + name + ")" : string.Empty);

            public static string Record(string id, string outcome) => id + "\t" + outcome + "\t" + string.Join(" ", Calls);

        """;

    private const string Typed = """
            public static string Show(string value) => value is null ? "null" : "\"" + value + "\"";

            public static int Key(string value) =>
                value is null ? 0 : int.Parse(value.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture);

            public static string MakeString(int number) =>
                number == 0 ? null! : "s" + FormattableString.Invariant($"{number}");

            public static string Show(List<string> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(Box value) =>
                value is null ? "null" : FormattableString.Invariant($"Box{value.Number}");

            public static int Key(Box value) => value is null ? 0 : value.Number;

            public static Box MakeBox(int number) => number == 0 ? null! : new Box(number);

            public static string Show(List<Box> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(int? value) => value is null ? "null" : FormattableString.Invariant($"{value}");

            public static int Key(int? value) => value ?? 0;

            public static int? MakeNullable(int number) => number == 0 ? null : number;

            public static string Show(List<int?> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Show(Tracked value) => FormattableString.Invariant($"Tracked{value.Number}");

            public static int Key(Tracked value) => value.Number;

            public static Tracked MakeTracked(int number) => new(number);

            public static string Show(List<Tracked> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

        """;

    private const string Tail = """
        }

        """;

    private const string Types = """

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
