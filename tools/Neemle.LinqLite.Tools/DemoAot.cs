using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoAot(string root, Func<ProcessCall, ProcessResult> run, TextWriter output, TextWriter error)
{
    public int Run(DemoAotRequest request)
    {
        var version = DemoVersionCommand.Find(root)
            ?? throw new ToolUsage("expected one Neemle.LinqLite nupkg in artifacts");
        var work = Directory.CreateTempSubdirectory("demo-aot").FullName;
        try
        {
            if (request.Log is not null)
            {
                File.WriteAllText(request.Log, "");
            }

            foreach (var mode in new[] { "off", "on" }.Where(mode => request.Mode is "both" || request.Mode == mode))
            {
                Image(request, mode, version, work);
            }

            return 0;
        }
        finally
        {
            Directory.Delete(work, true);
        }
    }

    private void Image(DemoAotRequest request, string mode, string version, string work)
    {
        var image = $"{request.Name}-{mode}-{request.Channel.Replace('.', '-')}";
        var common = Arguments(request, mode, version);
        Build(common, ["--target", "app", "-t", image]);
        var info = Path.Join(work, mode);
        Build(common, ["--target", "info", "--output", $"type=local,dest={info}"]);
        if (request.Generated is not null && mode == "on")
        {
            var generated = Path.Join(request.Generated, mode, "gen");
            Build(common, ["--target", "gen", "--output", $"type=local,dest={generated}"]);
        }

        var binary = Binary(mode, image, work);
        var printed = Path.Join(work, mode + ".out");
        Keep(request, mode, binary);
        var call = new ProcessCall("docker", ["run", "--rm", image, .. request.Arguments]) { OutputFile = printed };
        var errors = Checked(call).Errors;
        if (request.Keep is not null)
        {
            File.Copy(printed, Path.Join(request.Keep, mode, OracleArtifacts.Output), true);
            File.WriteAllText(Path.Join(request.Keep, mode, OracleArtifacts.SwitchFile), errors);
        }

        Compare(request, mode, printed);
        Print(request, $"{request.Channel} {mode}: {File.ReadAllText(Path.Join(info, "info.txt")).TrimEnd('\n')}");
    }

    private static string[] Arguments(DemoAotRequest request, string mode, string version)
    {
        string[] variables =
        [
            $"CHANNEL={request.Channel}", $"LINQLITE_VERSION={version}",
            $"LINQLITE_ENABLED={(mode == "on" ? "true" : "false")}", $"OPTIMIZATION={request.Optimization}",
            $"MSBUILD_EXTRA={request.Extra}", $"PROJECT={request.Project}", $"BIN={request.Binary}",
        ];
        return ["-f", "docker/demo-aot.Dockerfile", "--progress=plain",
            .. variables.SelectMany(variable => new[] { "--build-arg", variable })];
    }

    private void Build(string[] common, string[] target)
    {
        Func<IReadOnlyList<string>, int> docker = arguments =>
            run(new ProcessCall("docker", arguments) { Folder = root, Inherited = true }).ExitCode;
        var code = new DockerBuildCommand(docker, error).Run([.. common, "--", .. target]);
        if (code != 0)
        {
            throw new ToolFailure($"docker build failed with exit code {code}");
        }
    }

    private string Binary(string mode, string image, string work)
    {
        var archive = Path.Join(work, mode + ".tar");
        Checked(new ProcessCall("docker", ["save", "-o", archive, image]));
        var binary = Path.Join(work, mode + ".app");
        try
        {
            SavedImage.Extract(archive, Path.Join(work, mode + "-image"), binary);
        }
        catch (ToolFailure failure)
        {
            throw new ToolFailure($"{mode}: {failure.Message}");
        }

        var kind = Checked(new ProcessCall("file", ["-b", binary])).Output;
        return Regex.IsMatch(kind, "statically linked|static-pie linked")
            ? binary
            : throw new ToolFailure($"{mode}: binary is not static");
    }

    private static void Keep(DemoAotRequest request, string mode, string binary)
    {
        if (request.Keep is null)
        {
            return;
        }

        var folder = Directory.CreateDirectory(Path.Join(request.Keep, mode)).FullName;
        var target = Path.Join(folder, request.Binary);
        File.Copy(binary, target, true);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(target, File.GetUnixFileMode(target)
                | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        }
    }

    private void Compare(DemoAotRequest request, string mode, string printed)
    {
        if (request.Arguments.Count > 0 || request.Expected.Length == 0)
        {
            return;
        }

        var expected = Path.IsPathRooted(request.Expected) ? request.Expected : Path.Join(root, request.Expected);
        if (File.ReadAllBytes(printed).SequenceEqual(File.ReadAllBytes(expected)))
        {
            return;
        }

        foreach (var line in LineDifference.Of(File.ReadAllLines(printed), File.ReadAllLines(expected)))
        {
            error.WriteLine(line);
        }

        throw new ToolFailure($"{mode}: output differs from {request.Expected}");
    }

    private void Print(DemoAotRequest request, string line)
    {
        output.WriteLine(line);
        if (request.Log is not null)
        {
            File.AppendAllText(request.Log, line + "\n");
        }
    }

    private ProcessResult Checked(ProcessCall call)
    {
        var result = run(call);
        error.Write(result.Errors);
        return result.ExitCode == 0
            ? result
            : throw new ToolFailure(
                $"{call.File} {string.Join(' ', call.Arguments)} failed with exit code {result.ExitCode}");
    }
}
