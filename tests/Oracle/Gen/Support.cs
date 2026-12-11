namespace LinqLite.Oracle;

internal static class Support
{
    public const string Source = """
        internal static class Trace
        {
            private static readonly List<string> Calls = [];

            private static int? predicateThrowsOn;

            private static int? selectorThrowsOn;

            public static void Reset(int? predicateThrowsOn = null, int? selectorThrowsOn = null)
            {
                Calls.Clear();
                Trace.predicateThrowsOn = predicateThrowsOn;
                Trace.selectorThrowsOn = selectorThrowsOn;
            }

            public static int[]? NullArray() => null;

            public static List<int>? NullList() => null;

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

            public static string Show(int value) => FormattableString.Invariant($"{value}");

            public static string Show(List<int> value) => "[" + string.Join(",", value.ConvertAll(Show)) + "]";

            public static string Snapshot(IEnumerable<int>? source) => source is null ? string.Empty : string.Join(",", source);

            public static string Guard(IEnumerable<int>? source, object result, string before) =>
                (ReferenceEquals(source, result) ? "!aliased" : string.Empty) + (Snapshot(source) == before ? string.Empty : "!source-changed");

            public static string Failure(Exception e) =>
                "!" + e.GetType().FullName + (e is ArgumentException { ParamName: { } name } ? "(" + name + ")" : string.Empty);

            public static string Record(string id, string outcome) => id + "\t" + outcome + "\t" + string.Join(" ", Calls);
        }
        """;
}
