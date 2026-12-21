using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A timed or counted row of a consumer program is read as the least of fresh processes, so that a spike of one
// process (a table of the runtime that grows, a first use of a pool) does not decide a row and a regression, which
// shows in every process, does. The consumer is the caller's: a counted row of an allocation test builds through
// AllocationConsumer, a pure time test through ConsumerBuild.
internal static class FreshRuns
{
    public const int Processes = 3;

    public static (Dictionary<string, double> Rows, ConsumerResult Last) Least(
        Func<string, string[], ConsumerResult> consumer,
        string program,
        params string[] properties)
    {
        var rows = new Dictionary<string, double>();
        ConsumerResult? last = null;
        for (var run = 0; run < Processes; run++)
        {
            last = consumer(program, properties);
            Assert.True(last.ExitCode == 0, last.BuildLog + last.Output);
            foreach (var parts in last.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('|')))
            {
                var value = double.Parse(parts[1], CultureInfo.InvariantCulture);
                rows[parts[0]] = rows.TryGetValue(parts[0], out var seen) ? Math.Min(seen, value) : value;
            }
        }

        return (rows, last!);
    }
}
