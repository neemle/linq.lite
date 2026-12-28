using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoImage(
    DemoImageRequest request,
    Func<ProcessCall, ProcessResult> run,
    TextWriter output,
    TextWriter error)
{
    public int Restore()
    {
        var call = Dotnet(
            ["restore", request.Project, "-r", request.Rid, "--nologo", "-p:Configuration=Release",
                .. request.Properties()]);
        return run(call with { Inherited = true }).ExitCode;
    }

    public int Publish()
    {
        var log = Log();
        Require(!Regex.IsMatch(log, "CS8032|AD0001"), "generator did not load");
        var generated = Generated();
        var binary = Path.Join(request.Out, "bin", request.Binary);
        var headers = Count("-lW", binary, "INTERP");
        var needed = Count("-dW", binary, "NEEDED");
        Require(headers == 0, "binary has a PT_INTERP header");
        Require(needed == 0, "binary has DT_NEEDED entries");
        var warnings = log.Split('\n').Where(line => Regex.IsMatch(line, "IL[23][0-9]{3}")).ToList();
        Info(generated, binary, warnings.Count);
        Maps();
        warnings.ForEach(error.WriteLine);
        Require(warnings.Count == 0, $"publish log has {warnings.Count} lines with IL2xxx or IL3xxx");
        return 0;
    }

    private static void Require(bool held, string problem)
    {
        if (!held)
        {
            throw new ToolFailure(problem);
        }
    }

    private string Log()
    {
        Directory.CreateDirectory(request.Out);
        var result = run(Dotnet(
            ["publish", request.Project, "-c", "Release", "-r", request.Rid, "--no-restore", "-warnaserror",
                "--nologo", "-o", Path.Join(request.Out, "bin"), .. request.Properties()]));
        var log = result.Output + result.Errors;
        File.WriteAllText(Path.Join(request.Out, "publish.log"), log);
        if (result.ExitCode != 0)
        {
            output.Write(log);
            throw new ToolFailure($"publish failed with exit code {result.ExitCode}");
        }

        return log;
    }

    private int Generated()
    {
        var count = Directory.Exists(request.Generated)
            ? Directory.GetFiles(request.Generated, "*.cs", SearchOption.AllDirectories).Length
            : 0;
        Require(
            request.Enabled == "true" ? count > 0 : count == 0,
            $"{count} generated sources with LINQLITE_ENABLED={request.Enabled}");
        return count;
    }

    private int Count(string option, string binary, string word)
    {
        var headers = Checked(new ProcessCall("readelf", [option, binary]));
        return headers.Split('\n').Count(line => line.Contains(word, StringComparison.Ordinal));
    }

    private void Info(int generated, string binary, int warnings)
    {
        var version = Checked(Dotnet(["--version"])).Trim();
        var line = string.Create(
            CultureInfo.InvariantCulture,
            $"sdk={version} rid={request.Rid} generated={generated} bytes={new FileInfo(binary).Length} ")
            + string.Create(
                CultureInfo.InvariantCulture,
                $"PT_INTERP=0 DT_NEEDED=0 IL2xxx_IL3xxx_warnings={warnings}\n");
        output.Write(line);
        File.WriteAllText(Path.Join(request.Out, "info.txt"), line);
    }

    // Only a publish that asks ILC for its map file leaves one; its statics go to the build log.
    private void Maps()
    {
        if (!Directory.Exists(request.Source))
        {
            return;
        }

        foreach (var map in Directory.GetFiles(request.Source, "*.map.xml", SearchOption.AllDirectories))
        {
            using var text = File.OpenText(map);
            output.WriteLine(MapStatics.Line(text));
        }
    }

    private ProcessCall Dotnet(IReadOnlyList<string> arguments)
    {
        return new ProcessCall("dotnet", arguments) { Folder = request.Source };
    }

    private string Checked(ProcessCall call)
    {
        var result = run(call);
        error.Write(result.Errors);
        Require(result.ExitCode == 0, $"{call.File} failed with exit code {result.ExitCode}");
        return result.Output;
    }
}
