using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class CachegrindRun
{
    public static IReadOnlyList<string> Arguments(string directory, IEnumerable<string> command)
    {
        var outFile = Path.Combine(directory, "cg.out.%p");
        return ["--tool=cachegrind", "--cache-sim=no", $"--cachegrind-out-file={outFile}", .. command];
    }

    public static Counted Count(
        string directory,
        IReadOnlyList<string> command,
        IReadOnlyDictionary<string, string>? variables)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }

        Directory.CreateDirectory(directory);
        var result = ProcessRunner.Capture("valgrind", Arguments(directory, command), variables);
        File.WriteAllText(Path.Combine(directory, "stdout"), result.Output);
        File.WriteAllText(Path.Combine(directory, "stderr"), result.Errors);
        if (result.ExitCode != 0)
        {
            var tail = string.Join('\n', result.Errors.Split('\n').TakeLast(30));
            throw new ToolFailure($"valgrind exited {result.ExitCode}: {string.Join(' ', command)}\n{tail}");
        }

        var files = Directory.GetFiles(directory, "cg.out.*");
        if (files.Length != 1 || new FileInfo(files[0]).Length == 0)
        {
            throw new ToolFailure($"no single non-empty cachegrind out file in {directory}");
        }

        return new Counted(IrLine.Parse(result.Errors), result.Output);
    }
}
