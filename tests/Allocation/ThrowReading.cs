using System.Globalization;

namespace LinqLite.Integration.Tests;

// What one throw cost: the bytes of the thread across the throw and its catch, the frames of the trace captured at
// the catch, and the exception type, ParamName and lambda calls.
internal sealed record ThrowReading(long Bytes, int Frames, string Outcome)
{
    public static ThrowReading Of(string[] parts, int at) => new(
        long.Parse(parts[at], CultureInfo.InvariantCulture),
        int.Parse(parts[at + 1], CultureInfo.InvariantCulture),
        parts[at + 2]);

    // The least bytes of the fresh processes, the most frames, and every outcome they saw.
    public static ThrowReading Least(IEnumerable<ThrowReading> readings)
    {
        var all = readings.ToList();
        return new ThrowReading(
            all.Min(reading => reading.Bytes),
            all.Max(reading => reading.Frames),
            string.Join(';', all.Select(reading => reading.Outcome).Distinct()));
    }
}
