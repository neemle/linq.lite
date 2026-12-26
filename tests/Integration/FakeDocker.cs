using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class FakeDocker
{
    public const string Printed = "one: 1\n";

    public List<ProcessCall> Calls { get; } = [];

    public string Kind { get; init; } = "ELF 64-bit LSB pie executable, static-pie linked, stripped";

    public string[] Files { get; init; } = ["app"];

    public int Layers { get; init; } = 1;

    public bool Compressed { get; init; }

    public string Output { get; init; } = Printed;

    public string Errors { get; init; } = "";

    public int BuildExit { get; init; }

    public static string Root()
    {
        var root = Directory.CreateTempSubdirectory("demo-aot-test").FullName;
        DemoReportFixture.Write(root, "artifacts/Neemle.LinqLite.1.2.3.nupkg", "");
        DemoReportFixture.Write(root, "samples/Demo/expected.txt", Printed);
        return root;
    }

    public ProcessResult Run(ProcessCall call)
    {
        Calls.Add(call);
        if (call.File == "file")
        {
            return new ProcessResult(0, Kind + "\n", "");
        }

        if (call.Arguments[0] == "build")
        {
            return new ProcessResult(Built(call.Arguments), "", "");
        }

        if (call.Arguments[0] == "save")
        {
            Save(call.Arguments[2]);
            return new ProcessResult(0, "", "");
        }

        File.WriteAllText(call.OutputFile!, Output);
        return new ProcessResult(0, "", Errors);
    }

    private int Built(IReadOnlyList<string> arguments)
    {
        var target = arguments[arguments.ToList().LastIndexOf("--target") + 1];
        var destination = arguments.FirstOrDefault(a => a.StartsWith("type=local,dest=", StringComparison.Ordinal));
        if (target == "info")
        {
            DemoReportFixture.Write(destination!["type=local,dest=".Length..], "info.txt", "sdk=x bytes=7\n");
        }

        return BuildExit;
    }

    private void Save(string archive)
    {
        var folder = Directory.CreateTempSubdirectory("image").FullName;
        var layer = new MemoryStream();
        using (var writer = new TarWriter(layer, leaveOpen: true))
        {
            foreach (var file in Files)
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, file)
                {
                    DataStream = new MemoryStream(Encoding.ASCII.GetBytes("binary")),
                });
            }
        }

        File.WriteAllBytes(Path.Join(folder, "layer.tar"), Compressed ? Zipped(layer.ToArray()) : layer.ToArray());
        var layers = string.Join(",", Enumerable.Repeat("\"layer.tar\"", Layers));
        File.WriteAllText(Path.Join(folder, "manifest.json"), $"[{{\"Layers\":[{layers}]}}]");
        TarFile.CreateFromDirectory(folder, archive, false);
    }

    private static byte[] Zipped(byte[] content)
    {
        var target = new MemoryStream();
        using (var zip = new GZipStream(target, CompressionMode.Compress))
        {
            zip.Write(content);
        }

        return target.ToArray();
    }
}
