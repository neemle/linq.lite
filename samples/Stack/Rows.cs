// Two roots, the chains of one and two links, each terminal that calls a lambda, over a small and a very large element.
static class Rows
{
    public static readonly Row[] All =
        [.. IntArrayRows.All, .. IntListRows.All, .. HugeArrayRows.All, .. HugeListRows.All, .. OtherRows.All];
}
