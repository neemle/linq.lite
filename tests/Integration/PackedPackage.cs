// Packs src/Package once and exposes the produced nupkg: its entries, its nuspec and the restored Composer package.
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace LinqLite.Integration.Tests;

public sealed class PackedPackage : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("linqlite-pack-").FullName;
    private readonly string nupkg;

    public PackedPackage()
    {
        var root = RepoRoot.Find();
        var pack = Dotnet(
            root,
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
                directory,
            ]);
        if (pack.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "dotnet pack src/Package -c Release -warnaserror failed:" + Environment.NewLine + pack.Text);
        }

        nupkg = Directory.EnumerateFiles(directory, "*.nupkg").Single();
        using var archive = ZipFile.OpenRead(nupkg);
        Names = archive.Entries.Select(entry => entry.FullName).ToList();
        var nuspecName = Names.Single(IsRootNuspec);
        Nuspec = XDocument.Parse(Text(nuspecName));
        var property = Dotnet(
            root,
            [
                "msbuild",
                "src/Package/Package.csproj",
                "-getProperty:PkgNeemle_CSharpComposer",
                "-p:Configuration=Release",
                "-nologo",
                "-nodeReuse:false",
            ]);
        ComposerDirectory = property.Output.Trim();
    }

    public IReadOnlyList<string> Names { get; }

    public XDocument Nuspec { get; }

    public string ComposerDirectory { get; }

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

    private static (int ExitCode, string Output, string Text) Dotnet(
        string workingDirectory,
        IEnumerable<string> arguments)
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
        using var process = Process.Start(start)!;
        var output = new StringBuilder();
        var text = new StringBuilder();
        process.OutputDataReceived += (_, e) => Append(e.Data, output, text);
        process.ErrorDataReceived += (_, e) => Append(e.Data, text);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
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
