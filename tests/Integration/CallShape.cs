namespace LinqLite.Integration.Tests;

internal sealed record CallShape(
    string Name,
    string Members,
    string Prelude,
    string Where,
    string Select,
    bool ZeroBytes)
{
    public bool NeedsClass => Members.Length > 0 || Where.Contains("Bias", StringComparison.Ordinal);

    public bool ArgumentChecked { get; init; }

    public string GenericWhere { get; init; } = Where;

    public string GenericSelect { get; init; } = Select;

    public bool Supports(string operators) =>
        !Prelude.Contains("Triple(", StringComparison.Ordinal) || (operators.Contains('W') && operators.Contains('S'));

    public override string ToString() => Name;
}
