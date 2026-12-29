namespace Neemle.LinqLite.Tools;

internal sealed record AllocRow(string Name, string Gate, long OffJit, long OnJit, long OffAot, long OnAot)
{
    public override string ToString()
    {
        return $"{Name} {Gate} {OffJit} {OnJit} {OffAot} {OnAot}";
    }
}
