namespace LinqLite.Oracle;

internal sealed record ExpressionOptions(string? Gate, string? Reenter, bool Rowed = false, bool NullTerminal = false)
{
    public bool NullResult { get; init; }

    public static readonly ExpressionOptions None = new(null, null);

    public static readonly ExpressionOptions Rows = new(null, null, true);
}
