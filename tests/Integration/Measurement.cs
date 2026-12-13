namespace LinqLite.Integration.Tests;

internal sealed record Measurement(long Worst, long Total)
{
    public static Measurement Of(HarnessResult result)
    {
        var parts = result.Output.Trim().Split(' ');
        return new Measurement(long.Parse(parts[0]), long.Parse(parts[1]));
    }

    public string Describe() => Worst + " and " + Total;
}
