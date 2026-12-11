namespace LinqLite.Oracle;

public sealed class FamilyNotWholeException : InvalidOperationException
{
    public FamilyNotWholeException(string family, int written, int space)
        : base(family + " would write " + written + " of the " + space
            + " shapes of its space: a derived family is exhaustive and is never sampled, capped or filtered")
    {
    }
}
