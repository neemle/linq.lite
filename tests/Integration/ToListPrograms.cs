namespace LinqLite.Integration.Tests;

internal static class ToListPrograms
{
    public static readonly string[] Names = ["WhereToList", "SelectToList", "WhereSelectToList", "WhereWhereToList",
        "SelectSelectToList", "WhereSelectToText"];

    public static readonly int[] Lengths = [0, 1, 5, 100];

    public static string Source(string name, int length) =>
        ChainPrograms.Wrap(ChainPrograms.Array(length), Statement(name));

    public static int Links(string name) => name switch
    {
        "WhereToList" or "SelectToList" => 2,
        "WhereSelectToList" or "WhereWhereToList" or "SelectSelectToList" or "WhereSelectToText" => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static string Print(string list) =>
        "Console.WriteLine(" + list + ".Count + \" \" + " + list + ".Capacity + \" \" + string.Join(\",\", " + list
            + "));";

    private static string Statement(string name) => name switch
    {
        "WhereToList" => "var l = a.Where(x => T.P(x)).ToList(); " + Print("l"),
        "SelectToList" => "var l = a.Select(x => T.F(x)).ToList(); " + Print("l"),
        "WhereSelectToList" => "var l = a.Where(x => T.P(x)).Select(x => T.F(x)).ToList(); " + Print("l"),
        "WhereWhereToList" => "var l = a.Where(x => T.P(x)).Where(x => T.Q(x)).ToList(); " + Print("l"),
        "SelectSelectToList" => "var l = a.Select(x => T.F(x)).Select(x => T.F(x + 1)).ToList(); " + Print("l"),
        "WhereSelectToText" => "var l = a.Where(x => T.P(x)).Select(x => \"s\" + T.F(x)).ToList(); " + Print("l"),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
}
