namespace LinqLite.Oracle;

internal static class Support
{
    public const string Source = """
        internal static class Trace
        {
            private static readonly List<string> Calls = [];

            public static void Reset() => Calls.Clear();

            public static bool Pred(string tag, int x, bool answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return answer;
            }

            public static int Map(string tag, int x, int answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return answer;
            }

            public static string Show(int value) => FormattableString.Invariant($"{value}");

            public static string Show(List<int> value) => "[" + string.Join(",", value.Select(Show)) + "]";

            public static string Record(string id, string outcome) => id + "\t" + outcome + "\t" + string.Join(" ", Calls);
        }
        """;
}
