namespace LinqLite.Oracle;

internal sealed record ExpressionOptions(string? Gate, string? Reenter)
{
    public static readonly ExpressionOptions None = new(null, null);
}
