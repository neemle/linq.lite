using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// One project in one mode: a clean build, a build that changes nothing and a build after an edit.
internal sealed class BuildCostMeasure(Func<ProcessCall, ProcessResult> run, string packages)
{
    public BuildCostRow Row(string project, bool step)
    {
        var name = Path.GetFileName(project);
        Clear(Path.Join(project, "bin"));
        Clear(Path.Join(project, "obj"));
        var (clean, first) = Build(project, step);
        var (noop, second) = Build(project, step);
        File.AppendAllText(Path.Join(project, "Program.cs"), "\n// an edit\n");
        var (edited, third) = Build(project, step);
        var assembly = File.ReadAllBytes(Directory
            .EnumerateFiles(Path.Join(project, "bin"), name + ".dll", SearchOption.AllDirectories).Single());
        using var image = new PEReader(new MemoryStream(assembly));
        var reader = image.GetMetadataReader();
        return new BuildCostRow(
            name,
            step,
            clean,
            noop,
            edited,
            assembly.LongLength,
            Convert.ToHexStringLower(SHA256.HashData(assembly)),
            reader.MethodDefinitions.Count,
            reader.CustomAttributes.Count,
            Records(project),
            string.Join(" / ", first, second, third));
    }

    private static int Records(string project)
    {
        var generated = Path.Join(project, "obj", "generated");
        return Directory.Exists(generated)
            ? Directory.EnumerateFiles(generated, "*.cs", SearchOption.AllDirectories)
                .Sum(file => Regex.Count(File.ReadAllText(file), @"\[QuerySiteAttribute\("))
            : 0;
    }

    private static void Clear(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    private static DateTime? Stamp(string project)
    {
        var folder = Path.Join(project, "obj");
        var stamp = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.LinqLiteQueries.stamp", SearchOption.AllDirectories)
                .SingleOrDefault()
            : null;
        return stamp is null ? null : File.GetLastWriteTimeUtc(stamp);
    }

    // Whether the step ran, by its stamp, and the time the build states.
    private (bool Ran, string Elapsed) Build(string project, bool step)
    {
        var before = Stamp(project);
        var result = run(new ProcessCall("dotnet",
        [
            "build", "-c", "Release", "-nodeReuse:false", "-tl:off", "-clp:Summary;PerformanceSummary",
            "-p:EmitCompilerGeneratedFiles=true",
            "-p:CompilerGeneratedFilesOutputPath=obj/generated",
            "-p:LinqLiteQueryRewrite=" + (step ? "true" : "false"),
        ])
        {
            Folder = project,
            Variables = new Dictionary<string, string> { ["NUGET_PACKAGES"] = packages },
        });
        if (result.ExitCode != 0)
        {
            throw new ToolFailure($"build-costs: {project}: the build failed\n{result.Output}{result.Errors}");
        }

        var after = Stamp(project);
        return (after is not null && after != before, Elapsed(result.Output));
    }

    // The whole build and, where the log names it, the step's target, both from the log's own summary.
    private static string Elapsed(string log)
    {
        var build = Regex.Match(log, @"Time Elapsed (\S+)").Groups[1].Value;
        var target = Regex.Match(log, @"(\d+) ms\s+LinqLiteRewriteQueries\s").Groups[1].Value;
        return target.Length == 0 ? build : $"{build}, step {target} ms";
    }
}
