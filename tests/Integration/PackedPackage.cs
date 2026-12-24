// Packs src/Package once and exposes the produced nupkg: its entries, its nuspec and the restored Composer package.
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace LinqLite.Integration.Tests;

public sealed class PackedPackage : IDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(10);

    private readonly string directory = Directory.CreateTempSubdirectory("linqlite-pack-").FullName;
    private readonly string nupkg;

    public PackedPackage()
    {
        try
        {
            var root = RepoRoot.Find();
            nupkg = Pack(root, directory);
            using var archive = ZipFile.OpenRead(nupkg);
            Names = archive.Entries.Select(entry => entry.FullName).ToList();
            Nuspec = XDocument.Parse(Text(Names.Single(IsRootNuspec)));
            var properties = Properties(root);
            ComposerDirectory = properties["PkgNeemle_CSharpComposer"];
            PackageId = properties["PackageId"];
            PackageVersion = properties["PackageVersion"];
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public string FileName => nupkg;

    public IReadOnlyList<string> Names { get; }

    public XDocument Nuspec { get; }

    public string ComposerDirectory { get; }

    public string PackageId { get; }

    public string PackageVersion { get; }

    public IEnumerable<XElement> Metadata(string name) =>
        Nuspec.Root!.Elements()
            .Single(element => element.Name.LocalName == "metadata")
            .Elements()
            .Where(element => element.Name.LocalName == name);

    public string Text(string name)
    {
        using var archive = ZipFile.OpenRead(nupkg);
        var entry = archive.GetEntry(name)
            ?? throw new InvalidOperationException(
                "the nupkg has no entry " + name + "; its entries are: " + string.Join(", ", Names));
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static bool IsRootNuspec(string name) =>
        name.EndsWith(".nuspec", StringComparison.Ordinal) && !name.Contains('/');

    private static string Pack(string root, string output)
    {
        string[] arguments =
        [
            "pack",
            "src/Package",
            "-c",
            "Release",
            "-warnaserror",
            "-nologo",
            "-nodeReuse:false",
            "-p:UseSharedCompilation=false",
            "-o",
            output,
        ];
        var pack = Dotnet(root, arguments);
        if (pack.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "dotnet pack src/Package -c Release -warnaserror failed:" + Environment.NewLine + pack.Text);
        }

        return Directory.EnumerateFiles(output, "*.nupkg").Single();
    }

    private static Dictionary<string, string> Properties(string root)
    {
        string[] arguments =
        [
            "msbuild",
            "src/Package/Package.csproj",
            "-getProperty:PkgNeemle_CSharpComposer,PackageId,PackageVersion",
            "-p:Configuration=Release",
            "-nologo",
            "-nodeReuse:false",
        ];
        var result = Dotnet(root, arguments);
        using var json = JsonDocument.Parse(result.Output);
        return json.RootElement.GetProperty("Properties").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString()!);
    }

    private static ProcessStartInfo Start(string workingDirectory, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        return start;
    }

    private static (int ExitCode, string Output, string Text) Dotnet(
        string workingDirectory,
        IEnumerable<string> arguments)
    {
        using var process = Process.Start(Start(workingDirectory, arguments))!;
        var output = new StringBuilder();
        var text = new StringBuilder();
        process.OutputDataReceived += (_, e) => Append(e.Data, output, text);
        process.ErrorDataReceived += (_, e) => Append(e.Data, text);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        using var deadline = new CancellationTokenSource(Deadline);
        try
        {
            process.WaitForExitAsync(deadline.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(
                "dotnet " + string.Join(' ', arguments) + " did not finish within " + Deadline
                + " and was killed; its output so far:" + Environment.NewLine + text);
        }

        return (process.ExitCode, output.ToString(), text.ToString());
    }

    private static void Append(string? line, params StringBuilder[] targets)
    {
        if (line is null)
        {
            return;
        }

        foreach (var target in targets)
        {
            lock (target)
            {
                target.AppendLine(line);
            }
        }
    }
}
