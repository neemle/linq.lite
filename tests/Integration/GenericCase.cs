namespace LinqLite.Integration.Tests;

internal sealed record GenericCase(
    string Name,
    Func<Func<string, string>, string> Member,
    string Call,
    string Expected,
    int Interceptors)
{
    public const string Emitted = "Intercepted";

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    public static string Array(string element) => element + "[]";

    public static string List(string element) => "List<" + element + ">";

    public static string ArrayValue => "new[] { 1, 2, 3, 4 }";

    public static string ListValue => "new List<int> { 1, 2, 3, 4 }";

    public bool IsEmitted => Expected == Emitted;

    public static string ArrayPairs => "new KeyValuePair<int, int>[] { new(1, 2), new(3, 4) }";

    public static string ListPairs => "new List<KeyValuePair<int, int>> { new(1, 2), new(3, 4) }";

    public string Program(bool overList)
    {
        var call = Call
            .Replace("VALUE", overList ? ListValue : ArrayValue, StringComparison.Ordinal)
            .Replace("PAIRS", overList ? ListPairs : ArrayPairs, StringComparison.Ordinal);
        return Header + "Console.WriteLine(" + call + ");\n\n"
            + "static class G\n{\n    " + Member(overList ? List : Array) + "\n}\n";
    }
}
