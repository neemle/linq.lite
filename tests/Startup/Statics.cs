using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

#pragma warning disable CS0169, CS0649
// The reference statics of one call site, 8 slots 16 references apart, without any chain: what they cost at start-up.
[StructLayout(LayoutKind.Auto)]
internal static class Site0
{
    private static object? s0, s0a, s0b, s0c, s0d, s0e, s0f, s0g, s0h, s0i, s0j, s0k, s0l, s0m, s0n, s0o;
    private static object? s1, s1a, s1b, s1c, s1d, s1e, s1f, s1g, s1h, s1i, s1j, s1k, s1l, s1m, s1n, s1o;
    private static object? s2, s2a, s2b, s2c, s2d, s2e, s2f, s2g, s2h, s2i, s2j, s2k, s2l, s2m, s2n, s2o;
    private static object? s3, s3a, s3b, s3c, s3d, s3e, s3f, s3g, s3h, s3i, s3j, s3k, s3l, s3m, s3n, s3o;
    private static object? s4, s4a, s4b, s4c, s4d, s4e, s4f, s4g, s4h, s4i, s4j, s4k, s4l, s4m, s4n, s4o;
    private static object? s5, s5a, s5b, s5c, s5d, s5e, s5f, s5g, s5h, s5i, s5j, s5k, s5l, s5m, s5n, s5o;
    private static object? s6, s6a, s6b, s6c, s6d, s6e, s6f, s6g, s6h, s6i, s6j, s6k, s6l, s6m, s6n, s6o;
    private static object? s7, s7a, s7b, s7c, s7d, s7e, s7f, s7g, s7h, s7i, s7j, s7k, s7l, s7m, s7n, s7o;

    public static int Run(int[] items) => Interlocked.Exchange(ref Slot(items.Length), items) is null ? 0 : 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ref object? Slot(int at)
    {
        switch (at & 7)
        {
            case 0: return ref s0;
            case 1: return ref s1;
            case 2: return ref s2;
            case 3: return ref s3;
            case 4: return ref s4;
            case 5: return ref s5;
            case 6: return ref s6;
            default: return ref s7;
        }
    }
}
