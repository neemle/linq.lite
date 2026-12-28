using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The two builds once more under the size-optimised System.Linq: the switch is a run-time knob, nothing is rebuilt.
internal sealed class OracleCompactRun(
    Func<ProcessCall, ProcessResult> run,
    TextWriter output,
    TextWriter error,
    Stopwatch watch)
{
    private const string Speed = $"\"{OracleArtifacts.Switch}\": false";

    private const string Size = $"\"{OracleArtifacts.Switch}\": true";

    public void Run(string work, OracleExpectation expected)
    {
        Mode(OracleArtifacts.Off, work, expected);
        Mode(OracleArtifacts.On, work, expected);
    }

    private void Mode(string name, string work, OracleExpectation expected)
    {
        var target = Path.Join(work, name);
        var knobs = Path.Join(target, "bin", "Run.runtimeconfig.json");
        File.WriteAllText(knobs, File.ReadAllText(knobs).Replace(Speed, Size, StringComparison.Ordinal));
        var printed = Path.Join(target, OracleArtifacts.CompactOutput);
        var result = run(new ProcessCall("dotnet", [Path.Join(target, "bin", "Run.dll")]) { OutputFile = printed });
        File.WriteAllText(Path.Join(target, OracleArtifacts.CompactSwitchFile), result.Errors);
        if (Problem(result) is { } problem)
        {
            error.Write(result.Errors);
            throw new ToolFailure($"{name}: {problem}");
        }

        output.WriteLine($"{name}: compact run ended, {(long)watch.Elapsed.TotalSeconds} s since start");
        if (File.ReadAllBytes(printed).Count(b => b == (byte)'\n') != expected.Records)
        {
            throw new ToolFailure($"{name}: the compact run wrote another number of records than {expected.Records}");
        }
    }

    private static string? Problem(ProcessResult result)
    {
        if (result.ExitCode != 0)
        {
            return $"the compact run failed with exit code {result.ExitCode}";
        }

        return result.Errors.ReplaceLineEndings("\n").Split('\n').Contains($"{OracleArtifacts.Switch}=True")
            ? null
            : "the run did not see the compact System.Linq";
    }
}
