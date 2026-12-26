using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Bytes: the worst single call, read by the program itself. Instructions: cachegrind Ir of 2C calls less that of
// C calls, so that start-up, compilation and warm-up cancel.
internal sealed class StrictMeter(string work, Func<ProcessCall, ProcessResult> run)
{
    public IReadOnlyList<string> Call(StrictBinary binary, IEnumerable<string> arguments)
    {
        var call = new ProcessCall(binary.Command[0], [.. binary.Command.Skip(1), .. arguments])
        {
            Variables = binary.Variables,
        };
        var result = run(call);
        return result.ExitCode == 0
            ? Lines(result.Output)
            : throw new ToolFailure($"strict: the program exited {result.ExitCode}\n{result.Errors}");
    }

    // Shape and length to the bytes and the result of the program's line.
    public Dictionary<(string, int), (long Bytes, string Result)> Bytes(StrictBinary binary)
    {
        var lengths = StrictLength.All.Select(length => Text(length.Length));
        return Call(binary, ["--bytes", .. lengths])
            .Select(line => line.Split(' '))
            .ToDictionary(
                words => (words[0], int.Parse(words[1], CultureInfo.InvariantCulture)),
                words => (long.Parse(words[2], CultureInfo.InvariantCulture), words[3]));
    }

    public (long Ir, string Output) Instructions(
        StrictBinary binary, string shape, StrictLength length, string directory)
    {
        var once = Count(binary, shape, length, length.Calls, directory);
        var twice = Count(binary, shape, length, length.Calls * 2, directory);
        return (twice.Ir - once.Ir, twice.Output.Trim());
    }

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string[] Lines(string output)
    {
        return output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private Counted Count(StrictBinary binary, string shape, StrictLength length, int calls, string directory)
    {
        List<string> command = [.. binary.Command, shape, Text(length.Length), Text(calls), Text(length.Warmup)];
        return CachegrindRun.Count(Path.Join(work, directory), command, binary.Variables);
    }
}
