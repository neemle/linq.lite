namespace LinqLite.Oracle;

internal sealed record LambdaContext(Domain From, Domain To, string TagPrefix, string? Gate, bool IsNull)
{
    public static LambdaContext Plain(bool isNull) => new(Domain.Int, Domain.Int, string.Empty, null, isNull);
}
