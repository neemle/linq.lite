using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Neemle.LinqLite.Tools;

// Samples how busy the processors are while a shard runs. It reports and gates nothing; without /proc/stat it is silent.
internal sealed class LoadProbe : IDisposable
{
    private const string Processes = "/proc";

    private const string Source = "/proc/stat";

    private const string CompilerServer = "VBCSCompiler";

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(5);

    private readonly List<double> samples = [];

    private readonly Lock gate = new();

    private readonly Timer timer;

    private CpuTimes? last = Read();

    private int servers;

    public LoadProbe()
    {
        timer = new Timer(_ => Sample(), null, Pause, Pause);
    }

    public static string? Report(IReadOnlyCollection<double> busy, int processors, int servers)
    {
        return busy.Count == 0
            ? null
            : $"load: busy {FixedFormat.Format(busy.Min(), 0)} min, {FixedFormat.Format(busy.Average(), 0)} mean, "
                + $"{FixedFormat.Format(busy.Max(), 0)} max percent of {processors} processors "
                + $"in {busy.Count} samples; compiler servers at once: {servers}";
    }

    public string? Finish()
    {
        timer.Dispose();
        lock (gate)
        {
            return Report(samples, Environment.ProcessorCount, servers);
        }
    }

    public void Dispose()
    {
        timer.Dispose();
    }

    private static CpuTimes? Read()
    {
        return File.Exists(Source) ? CpuTimes.Parse(File.ReadAllText(Source)) : null;
    }

    private static int Servers()
    {
        return Directory.EnumerateDirectories(Processes)
            .Where(path => Path.GetFileName(path).All(char.IsAsciiDigit))
            .Count(path => CommandLine(path).Contains(CompilerServer, StringComparison.Ordinal));
    }

    // A process that ends between the listing and the read has no command line.
    private static string CommandLine(string process)
    {
        try
        {
            return File.ReadAllText(Path.Join(process, "cmdline"));
        }
        catch (Exception gone) when (gone is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    private void Sample()
    {
        lock (gate)
        {
            var now = Read();
            if (now is { } current && last is { } earlier && current.BusyPercentSince(earlier) is { } busy)
            {
                samples.Add(busy);
                servers = Math.Max(servers, Servers());
            }

            last = now;
        }
    }
}
