using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

// x86-64 has an address floor: without it, under valgrind .NET compiles many methods unoptimised (LINQ-678).
internal static class CachegrindRun
{
    public static IReadOnlyList<string> Arguments(
        string directory, IEnumerable<string> command, Architecture architecture)
    {
        var outFile = Path.Join(directory, "cg.out.%p");
        string[] floor = architecture == Architecture.X64 ? ["--aspace-minaddr=0x200000000"] : [];
        return ["--tool=cachegrind", "--cache-sim=no", $"--cachegrind-out-file={outFile}", .. floor, .. command];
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
        var arguments = Arguments(directory, command, RuntimeInformation.OSArchitecture);
        var result = ProcessRunner.Capture("valgrind", arguments, variables);
        File.WriteAllText(Path.Join(directory, "stdout"), result.Output);
        File.WriteAllText(Path.Join(directory, "stderr"), result.Errors);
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
