namespace Neemle.LinqLite.Tools;

// The cells of one family by status.
internal sealed record LedgerCount(string Family, bool Done, int Generated, int Refused, int NotBuilt)
{
    public int Cells => Generated + Refused + NotBuilt;
}
