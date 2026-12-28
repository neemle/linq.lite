using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleRun(string root, Func<ProcessCall, ProcessResult> run, TextWriter output, TextWriter error)
{
    private readonly Stopwatch watch = Stopwatch.StartNew();

    public int Run(string? shard, string work)
    {
        var generator = new OracleGenerator(root, run, output, error);
        var lines = generator.Run(shard, work);
        generator.Summary(lines);
        var expected = OracleExpectation.Read(lines);
        Mode("off", false, work, expected);
        Mode("on", true, work, expected);
        var report = Path.Join(work, "on", "report.sarif");
        if (!File.Exists(report) || new FileInfo(report).Length == 0)
        {
            throw new ToolFailure($"on: the build wrote no report at {report}, check that ErrorLog is set and the "
                + "report diagnostics are enabled");
        }

        new OracleReportCheck(output, error).Run(report, lines, expected, Path.Join(work, "on", "gen"));
        Same(work, OracleArtifacts.Output);
        output.WriteLine("oracle: off and on identical");
        new OracleCompactRun(run, output, error, watch).Run(work, expected);
        Same(work, OracleArtifacts.CompactOutput);
        output.WriteLine("oracle: off and on identical with the size-optimised System.Linq");
        return 0;
    }

    private void Mode(string name, bool enabled, string work, OracleExpectation expected)
    {
        var target = Path.Join(work, name);
        var request = new ConsumerRequest("tests/Oracle/Run", "Run", name, enabled, target)
        {
            Arguments = [$"-p:ErrorLog={Path.Join(target, "report.sarif")}"],
        };
        var count = new ConsumerBuilder(root, run, error).Build(request);
        output.WriteLine($"{name}: {count} generated sources");
        output.WriteLine($"{name}: built, {(long)watch.Elapsed.TotalSeconds} s since start");
        var printed = Path.Join(target, "output.txt");
        var result = run(new ProcessCall("dotnet", [Path.Join(target, "bin", "Run.dll")]) { OutputFile = printed });
        File.WriteAllText(Path.Join(target, OracleArtifacts.SwitchFile), result.Errors);
        SpeedOptimised(name, result);
        output.WriteLine($"{name}: run ended, {(long)watch.Elapsed.TotalSeconds} s since start");
        var records = File.ReadAllBytes(printed).Count(b => b == (byte)'\n');
        output.WriteLine($"{name}: {records} records, {expected.Records} expected");
        if (records != expected.Records)
        {
            throw new ToolFailure($"{name}: records differ from the number printed by the generator");
        }
    }

    private void SpeedOptimised(string name, ProcessResult result)
    {
        var seen = result.Errors.ReplaceLineEndings("\n").Split('\n').Contains($"{OracleArtifacts.Switch}=False");
        if (result.ExitCode == 0 && seen)
        {
            return;
        }

        error.Write(result.Errors);
        throw new ToolFailure(
            result.ExitCode == 0
                ? $"{name}: the run did not see the speed-optimised System.Linq"
                : $"{name}: the run failed with exit code {result.ExitCode}");
    }

    private void Same(string work, string name)
    {
        var off = Path.Join(work, "off", name);
        var on = Path.Join(work, "on", name);
        if (File.ReadAllBytes(off).SequenceEqual(File.ReadAllBytes(on)))
        {
            return;
        }

        foreach (var (left, right) in File.ReadLines(off).Zip(File.ReadLines(on)))
        {
            if (left != right)
            {
                error.WriteLine($"first differing record: {left.Split('\t')[0]}");
                error.WriteLine($"off: {left}");
                error.WriteLine($"on:  {right}");
                break;
            }
        }

        throw new ToolFailure("oracle: off and on differ");
    }
}
