using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The NativeAOT smoke of the one nupkg in artifacts. tests/AotSmoke is published through docker/demo-aot.Dockerfile,
// which fails on a warning, an IL2xxx or IL3xxx line, a binary that is not static and generated sources in the wrong
// mode; every binary is run and the generator-on output is compared with the generator-off one.
internal sealed class AotSmokeCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    private const string Project = "tests/AotSmoke";

    // Each with the default optimisation, not size. The third takes the size-optimised System.Linq; the others pass
    // nothing about it, so the package decides.
    private static readonly (string Name, string Properties, bool SizeOptimized)[] Variants =
    [
        ("default", "", false),
        ("resource-keys", "-p:UseSystemResourceKeys=true", false),
        ("compact", "-p:UseSizeOptimizedLinq=true", true),
    ];

    private readonly ToolContext tool = context ?? ToolContext.Process;

    private readonly Func<ProcessCall, ProcessResult> calls = run ?? ProcessCalls.Run;

    public string Name => "aot-smoke";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 1)
        {
            throw new ToolUsage("usage: aot-smoke <channel>");
        }

        var channel = args[0].EndsWith(".x", StringComparison.Ordinal) ? args[0][..^2] : args[0];
        var version = Candidate(Path.Join(root, "artifacts"));
        var outputs = Variants
            .Select(variant => Compare(root, channel, version, variant))
            .ToDictionary(printed => printed.Variant, printed => printed.Output, StringComparer.Ordinal);
        AotSmokeOutput.Differ(outputs["default"], outputs["resource-keys"], "UseSystemResourceKeys=true");
        AotSmokeOutput.Differ(outputs["default"], outputs["compact"], "UseSizeOptimizedLinq=true");
        return 0;
    }

    // The version of the one nupkg; refused unless the hash recorded beside it is the hash of the file.
    private string Candidate(string artifacts)
    {
        var found = Directory.Exists(artifacts) ? Directory.GetFiles(artifacts, "*.nupkg") : [];
        if (found.Length != 1)
        {
            throw new ToolFailure(
                $"aot-smoke: expected one nupkg in {artifacts.Safe()}, found {found.Length}");
        }

        var hash = ArtifactDigest.Sha256(found[0]);
        var record = found[0] + ".sha256";
        if (!File.Exists(record) || !File.ReadAllText(record).StartsWith(hash + " ", StringComparison.Ordinal))
        {
            throw new ToolFailure($"aot-smoke: {record.Safe()} does not record the SHA-256 {hash} of the nupkg");
        }

        var package = PackageContents.Read(found[0]).Package;
        tool.Output.WriteLine($"candidate: id {package.Name}, version {package.Version}, SHA-256 {hash}");
        return package.Version;
    }

    // The generator-off output of a variant, after the generator-on output was found equal to it.
    private (string Variant, string Output) Compare(
        string root,
        string channel,
        string version,
        (string Name, string Properties, bool SizeOptimized) variant)
    {
        var off = Published(root, channel, version, variant.Name, variant.Properties, false);
        var on = Published(root, channel, version, variant.Name, variant.Properties, true);
        var lines = AotSmokeOutput.Require(variant.Name, off, on);
        AotSmokeOutput.Mode(variant.Name, off, variant.SizeOptimized);
        tool.Output.WriteLine($"aot-smoke: {variant.Name}: generator on equals generator off on {lines} lines");
        return (variant.Name, off);
    }

    private string Published(
        string root,
        string channel,
        string version,
        string variant,
        string properties,
        bool enabled)
    {
        var image = $"aot-smoke-{variant}-{(enabled ? "on" : "off")}";
        Func<IReadOnlyList<string>, int> docker = arguments =>
            calls(new ProcessCall("docker", arguments) { Folder = root, Inherited = true }).ExitCode;
        var code = new DockerBuildCommand(docker, error).Run(
        [
            "-f", "docker/demo-aot.Dockerfile", "--progress=plain",
            "--build-arg", "CHANNEL=" + channel,
            "--build-arg", "LINQLITE_VERSION=" + version,
            "--build-arg", "LINQLITE_ENABLED=" + (enabled ? "true" : "false"),
            "--build-arg", "OPTIMIZATION=",
            "--build-arg", "MSBUILD_EXTRA=" + properties,
            "--build-arg", "PROJECT=" + Project,
            "--build-arg", "BIN=AotSmoke",
            "--", "--target", "app", "-t", image,
        ]);
        if (code != 0)
        {
            throw new ToolFailure($"aot-smoke: the publish of {image} failed with exit code {code}");
        }

        var binary = calls(new ProcessCall("docker", ["run", "--rm", "--network", "none", image]));
        return binary.ExitCode == 0
            ? binary.Output
            : throw new ToolFailure(
                $"aot-smoke: {image} failed with exit code {binary.ExitCode}: {binary.Errors.Safe()}");
    }
}
