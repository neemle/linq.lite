using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class ConsumerBuilder(string root, Func<ProcessCall, ProcessResult> run, TextWriter error)
{
    private static readonly string[] BuildTime =
    [
        "Neemle.CSharpComposer.dll", "Neemle.LinqLite.Build.dll", "Neemle.LinqLite.Emit.dll",
        "Neemle.LinqLite.Generator.dll",
    ];

    public int Build(ConsumerRequest request)
    {
        var version = Version(request);
        Directory.CreateDirectory(request.Out);
        var log = Path.Join(request.Out, "build.log");
        var result = run(Call(request, version));
        File.WriteAllText(log, result.Output + result.Errors);
        if (result.ExitCode != 0)
        {
            error.Write(File.ReadAllText(log));
            throw new ToolFailure($"{request.Name}: the build failed with exit code {result.ExitCode}");
        }

        return Verify(request, log);
    }

    private string Version(ConsumerRequest request)
    {
        if (!Path.IsPathRooted(request.Out))
        {
            throw new ToolUsage($"{request.Name}: the output path must be absolute, got {request.Out}");
        }

        var wanted = $"Neemle.LinqLite.{Declared()}.nupkg";
        var folder = Path.Join(root, "artifacts");
        var packages = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.nupkg") : [];
        if (packages.Length != 1 || Path.GetFileName(packages[0]) != wanted)
        {
            throw new ToolUsage($"{request.Name}: artifacts must hold exactly one nupkg, artifacts/{wanted}");
        }

        if (Directory.Exists(request.Out) && Directory.EnumerateFileSystemEntries(request.Out).Any())
        {
            throw new ToolUsage(
                $"{request.Name}: the output folder {request.Out} exists and is not empty, use a fresh folder");
        }

        return DemoVersionCommand.Find(root)!;
    }

    private string Declared()
    {
        var project = File.ReadAllText(Path.Join(root, "src", "Package", "Package.csproj"));
        var prefix = Regex.Match(project, "<VersionPrefix>(.*)</VersionPrefix>").Groups[1].Value;
        var suffix = Regex.Match(project, "<VersionSuffix>(.*)</VersionSuffix>").Groups[1].Value;
        return suffix.Length == 0 ? prefix : $"{prefix}-{suffix}";
    }

    private ProcessCall Call(ConsumerRequest request, string version)
    {
        var output = request.Out;
        List<string> arguments =
        [
            "build", Path.Join(root, request.Project), "-c", "Release", "-warnaserror",
            "--artifacts-path", Path.Join(output, "art"), "-o", Path.Join(output, "bin"),
            $"-p:LinqLitePackageVersion={version}",
            .. request.Arguments,
            $"-p:LinqLiteEnabled={(request.Enabled ? "true" : "false")}",
            "-p:EmitCompilerGeneratedFiles=true",
            $"-p:CompilerGeneratedFilesOutputPath={Path.Join(output, "gen")}",
        ];
        return new ProcessCall("dotnet", arguments)
        {
            Variables = new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Join(output, "packages") },
        };
    }

    private static int Verify(ConsumerRequest request, string log)
    {
        if (Regex.IsMatch(File.ReadAllText(log), "CS8032|AD0001"))
        {
            throw new ToolFailure($"{request.Name}: generator did not load");
        }

        var generated = Path.Join(request.Out, "gen");
        var count = Directory.Exists(generated)
            ? Directory.GetFiles(generated, "*.cs", SearchOption.AllDirectories).Length
            : 0;
        if (!request.Enabled && count > 0)
        {
            throw new ToolFailure($"{request.Name}: generated sources with the generator off");
        }

        var binaries = Path.Join(request.Out, "bin");
        if (!File.Exists(Path.Join(binaries, request.Assembly + ".dll")))
        {
            throw new ToolFailure($"{request.Name}: {request.Assembly}.dll missing");
        }

        if (BuildTime.Any(name => Directory.GetFiles(binaries, name, SearchOption.AllDirectories).Length > 0))
        {
            throw new ToolFailure($"{request.Name}: build-time assembly in the output");
        }

        return count;
    }
}
