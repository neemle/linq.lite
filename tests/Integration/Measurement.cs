namespace LinqLite.Integration.Tests;

internal sealed record Measurement(long Worst, long Total, long FirstCall = -1, string Details = "")
{
    public static Measurement Of(HarnessResult result)
    {
        var lines = result.Output.Trim().Split('\n');
        var parts = lines[0].Trim().Split(' ');
        var first = parts.Length > 3 ? long.Parse(parts[3]) : -1;
        var details = string.Join('\n', lines.Skip(1));
        return new Measurement(long.Parse(parts[0]), long.Parse(parts[1]), first, details);
    }

    public string Describe() => Worst + " and " + Total + Position;

    private string Position => Total > 0 && FirstCall >= 0 ? " (first at call " + FirstCall + ")" : string.Empty;
}
