namespace LinqLite.Build;

// What became of one query chain: patched, or left on System.Linq with the reason.
public sealed class ChainPatch(string chain, string? reason)
{
    public string Chain { get; } = chain;

    public string? Reason { get; } = reason;

    public bool Applied => Reason is null;
}
