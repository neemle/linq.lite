using System.Net;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class PinsWorkspace : IDisposable
{
    private readonly string dockerfile;

    public PinsWorkspace(string floor, params string[] stages)
    {
        Root = Directory.CreateTempSubdirectory("linqlite-pins-").FullName;
        Directory.CreateDirectory(Path.Combine(Root, "docker"));
        dockerfile = Path.Combine(Root, "docker", "demo-aot.Dockerfile");
        File.WriteAllText(dockerfile, "ARG CHANNEL\n" + string.Join('\n', stages) + "\nFROM sdk-10.0 AS sdk-10.0.x\n");
        File.WriteAllText(Path.Combine(Root, "global.json"), "{\"sdk\":{\"version\":\"" + floor + "\"}}");
    }

    public string Root { get; }

    public string Dockerfile => File.ReadAllText(dockerfile);

    public static string Stage(string channel, string tag, string? digest = null)
    {
        var pin = digest is null ? string.Empty : "@" + digest;
        return $"FROM mcr.microsoft.com/dotnet/sdk:{tag}{pin} AS sdk-{channel}";
    }

    public (int ExitCode, string Output) Run(string subcommand, FakeRegistry registry)
    {
        using var http = new HttpClient(registry);
        using var output = new StringWriter();
        var code = PinsCommand.Execute([subcommand], Root, http, output);
        return (code, output.ToString());
    }

    public void DeleteDockerfile()
    {
        File.Delete(dockerfile);
    }

    public void Dispose()
    {
        Directory.Delete(Root, recursive: true);
    }
}
