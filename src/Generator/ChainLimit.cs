namespace LinqLite.Generator;

// The generated text grows with the square of the chain length, so a longer chain is left to System.Linq.
public static class ChainLimit
{
    public const int CallsBeforeTheLast = 65;

    internal static bool IsExceededBy(ChainWalk walk) => walk.Links.Length - 1 > CallsBeforeTheLast;
}
