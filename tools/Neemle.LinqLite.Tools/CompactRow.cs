namespace Neemle.LinqLite.Tools;

internal sealed record CompactRow(string Name, long Off, string Gate, long On)
{
    public override string ToString()
    {
        return $"{Name} {Off} {Gate} {On}";
    }
}
