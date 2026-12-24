using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class AllocRuns(string folder, IReadOnlyList<string> names)
{
    public List<string> Context { get; } = [];

    public List<AllocRow> Rows()
    {
        var jit = Split("jit");
        var aot = Split("aot");
        return names.Select((name, at) => new AllocRow(
            name,
            Column(jit.On[at], 2),
            Number(jit.Off[at]),
            Number(jit.On[at]),
            Number(aot.Off[at]),
            Number(aot.On[at]))).ToList();
    }

    private (List<string> Off, List<string> On) Split(string run)
    {
        var all = new[] { "off", "on" }
            .Select(mode => Path.Join(folder, $"{run}-{mode}.err"))
            .SelectMany(file => File.Exists(file) ? File.ReadAllLines(file) : [])
            .ToList();
        Context.AddRange(all.Where(Note).Select(line => $"{run}: {line}"));
        var lines = all.Where(line => !Note(line)).ToList();
        if (lines.Count != 2 * names.Count)
        {
            throw new ToolFailure($"{run}: expected {2 * names.Count} measure lines");
        }

        var split = (Off: lines.Take(names.Count).ToList(), On: lines.Skip(names.Count).ToList());
        Listed(run, "off", split.Off);
        Listed(run, "on", split.On);
        return split;
    }

    private static bool Note(string line)
    {
        return Regex.IsMatch(line, "^(gcmode|context) ");
    }

    private void Listed(string run, string mode, List<string> lines)
    {
        if (!lines.Select(line => Column(line, 0)).SequenceEqual(names))
        {
            throw new ToolFailure($"{run} {mode}: scenarios differ from expected.txt");
        }
    }

    private static string Column(string line, int at)
    {
        var words = line.Split(' ');
        return at < words.Length ? words[at] : "";
    }

    private static long Number(string line)
    {
        return long.TryParse(Column(line, 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n)
            ? n
            : throw new ToolFailure($"a measure line without a byte count: {line}");
    }
}
