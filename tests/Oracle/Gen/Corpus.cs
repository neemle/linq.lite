namespace LinqLite.Oracle;

internal static class Corpus
{
    private static readonly int[] Values = [3, -2, 7, 0, 5];

    public static IReadOnlyList<int> Lengths { get; } = [0, 1, 2, Values.Length];

    public static string ArrayLiteral(int length) =>
        length == 0 ? "new int[] { }" : "new int[] { " + string.Join(", ", Values.Take(length)) + " }";
}
