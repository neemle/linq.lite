// The scan classifies each declaring type once: the bytes it allocates must not grow with the number of member references that share a parent.
internal static class ScanAllocation
{
    internal static int Check(string directory)
    {
        var small = Path.Combine(directory, "small.dll");
        var large = Path.Combine(directory, "large.dll");
        MetadataFixture.Write(small, unrelatedRows: 1);
        MetadataFixture.Write(large, unrelatedRows: 4096);
        for (var i = 0; i < 3; i++) { Measure(small); Measure(large); }
        var extra = Measure(large) - Measure(small);
        const long budget = 65_536;
        Console.WriteLine($"{(extra <= budget ? "PASS" : "FAIL")}: scan allocation for 4095 extra member references: {extra} bytes (budget {budget})");
        return extra <= budget ? 0 : 1;
    }

    private static long Measure(string path)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var uses = Audit.Scan(path);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        if (uses.Count != 0) throw new InvalidOperationException("unexpected framework LINQ reference");
        return bytes;
    }
}
