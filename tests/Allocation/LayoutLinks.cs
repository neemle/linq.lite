namespace LinqLite.Integration.Tests;

// The calls of a layout: Where (W) and Select (S) take the delegate of their place, Skip (K) and Take (T) a count.
internal static class LayoutLinks
{
    public static bool Counts(char link) => link is 'K' or 'T';

    public static string Fluent(string layout) =>
        string.Concat(layout.Select((link, at) => "." + Method(link) + "(" + Argument(link, at) + ")"));

    public static string Static(string layout, string source) => Enumerable.Range(0, layout.Length).Aggregate(
        source,
        (text, at) => "Enumerable." + Method(layout[at]) + "(" + text + ", " + Argument(layout[at], at) + ")");

    private static string Method(char link) => link switch
    {
        'W' => "Where",
        'S' => "Select",
        'K' => "Skip",
        _ => "Take",
    };

    private static string Argument(char link, int at) => link switch
    {
        'K' => "1",
        'T' => "50",
        _ => "d" + at,
    };
}
