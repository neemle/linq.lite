using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// One Demo process in its --time mode: it stays alive for a round and waits, idle, until it is asked for a sample.
internal sealed class TimeWorker(Process process) : IDisposable
{
    public static TimeWorker Start(InstrBinary binary)
    {
        string[] arguments = [.. binary.Command.Skip(1), "--time"];
        var process = ProcessRunner.Pipe(binary.Command[0], arguments, binary.Variables);
        Pin(process);
        return new TimeWorker(process);
    }

    public static double Parse(string name, string? line)
    {
        var fields = line?.Split(' ') ?? [];
        if (fields.Length == 2 && fields[0] == name
            && double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var nanoseconds)
            && nanoseconds > 0)
        {
            return nanoseconds;
        }

        throw new ToolFailure($"{name}: no sample, the process answered: {line ?? "nothing, it ended"}");
    }

    public double Sample(string name)
    {
        process.StandardInput.WriteLine(name);
        process.StandardInput.Flush();
        return Parse(name, process.StandardOutput.ReadLine());
    }

    public void Dispose()
    {
        process.StandardInput.Close();
        if (!process.WaitForExit(TimeSpan.FromSeconds(30)))
        {
            process.Kill();
        }

        process.Dispose();
    }

    // The workers take turns on one processor, so they meet the same core and clock.
    private static void Pin(Process process)
    {
        if (OperatingSystem.IsLinux())
        {
            process.ProcessorAffinity = (nint)(1L << Math.Min(Environment.ProcessorCount - 1, 62));
        }
    }
}
