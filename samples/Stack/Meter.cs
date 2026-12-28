using System.Runtime.CompilerServices;

// The stack between a caller and the first lambda call of its chain, and how often the chain fits into 8 MB.
static unsafe class Meter
{
    private const int StackBytes = 32 * 1024 * 1024;

    private const int DepthBytes = 8 * 1024 * 1024;

    private static nint s_reached;

    private static nint s_floor;

    private static int s_depth;

    private static Func<int>? s_again;

    private static bool s_traced;

    private static string? s_trace;

    public static (long Gap, int Depth, int Answer) Measure(Row row, int warmCalls)
    {
        (long Gap, int Depth, int Answer) measured = default;
        OnItsOwnStack(() => measured = Measured(row, warmCalls));
        return measured;
    }

    public static bool Generated(Row row)
    {
        s_trace = null;
        s_traced = true;
        OnItsOwnStack(() => row.Call());
        s_traced = false;
        var trace = s_trace ?? throw new InvalidOperationException(row.Name + " calls no lambda");
        return trace.Contains("Neemle.LinqLite.Generated", StringComparison.Ordinal);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Enter()
    {
        byte mark;
        var here = (nint)(&mark);
        if (s_reached == 0) s_reached = here;
        if (s_traced) s_trace ??= Environment.StackTrace;
        if (s_again is not { } again) return;
        if (here < s_floor)
        {
            s_again = null;
            return;
        }

        s_depth++;
        again();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (long Gap, int Depth, int Answer) Measured(Row row, int warmCalls)
    {
        byte mark;
        for (var call = 1; call <= warmCalls; call++)
        {
            row.Call();
            if (call % 100 == 0) Thread.Sleep(20);
        }

        s_reached = 0;
        var answer = row.Call();
        if (s_reached == 0) throw new InvalidOperationException(row.Name + " calls no lambda");
        var gap = (nint)(&mark) - s_reached;
        s_floor = (nint)(&mark) - DepthBytes;
        s_again = row.Call;
        row.Call();
        return (gap, s_depth, answer);
    }

    private static void OnItsOwnStack(ThreadStart run)
    {
        var thread = new Thread(run, StackBytes);
        thread.Start();
        thread.Join();
    }
}
