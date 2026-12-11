namespace LinqLite.Integration.Tests;

internal sealed record GenericReleaseCase(
    string Name,
    string Chain,
    string Query,
    string First,
    string Second,
    params string[] Expected)
{
    public string Program(string probe) => probe
        .Replace("CHAIN", Chain, StringComparison.Ordinal)
        .Replace("QUERY", Query, StringComparison.Ordinal)
        .Replace("FIRST", First, StringComparison.Ordinal)
        .Replace("SECOND", Second, StringComparison.Ordinal);

    public string Output() => string.Concat(Expected.Select(line => line + Environment.NewLine));
}
