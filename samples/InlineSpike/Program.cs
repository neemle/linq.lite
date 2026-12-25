using System.Globalization;

namespace InlineSpike;

// InlineSpike <row> <size> <calls> <warmup> <hand|chain>. The caller subtracts a run of K calls from one of 2K.
internal static class Program
{
    private static int Main(string[] args)
    {
        var row = args[4] == "hand" ? HandRows.Of(args[0]) : Rows.Of(args[0]);
        var data = new Data(int.Parse(args[1], CultureInfo.InvariantCulture));
        var calls = int.Parse(args[2], CultureInfo.InvariantCulture);
        var warmup = int.Parse(args[3], CultureInfo.InvariantCulture);
        var answer = row(data);

        // Under tiered compilation the second tier arrives on another thread: give it time before the counted calls.
        for (var round = 0; warmup > 1 && round < 4; round++)
        {
            for (var at = 0; at < warmup; at++)
            {
                answer = row(data);
            }

            Thread.Sleep(300);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var total = 0L;
        for (var at = 0; at < calls; at++)
        {
            total += row(data);
        }

        var bytes = calls == 0 ? 0 : (GC.GetAllocatedBytesForCurrentThread() - before) / calls;
        if (total != answer * calls)
        {
            return 1;
        }

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{answer} {bytes}"));
        return 0;
    }
}
