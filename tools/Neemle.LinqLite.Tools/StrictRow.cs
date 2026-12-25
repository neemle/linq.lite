namespace Neemle.LinqLite.Tools;

// One shape at one length on one runtime. OffIr and OnIr are the instructions of Calls calls.
internal sealed record StrictRow(
    string Shape,
    string Runtime,
    int Length,
    long OffBytes,
    long OnBytes,
    long OffIr,
    long OnIr,
    int Calls,
    bool SameResult)
{
    public double OffPerCall => OffIr / (double)Calls;

    public double OnPerCall => OnIr / (double)Calls;
}
