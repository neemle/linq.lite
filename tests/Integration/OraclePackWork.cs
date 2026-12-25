using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class OraclePackWork : IDisposable
{
    public const string Program = "class OracleProgram;\n";
    public const string Counts = "7 11 5 2 9";

    public static IReadOnlyDictionary<string, string> Tree { get; } = new Dictionary<string, string>
    {
        ["dir/x.g.cs"] = "class Nested;",
        ["a.g.cs"] = "class One;",
        ["Z.g.cs"] = "class Upper;",
    };

    public string Root { get; } = Directory.CreateTempSubdirectory("oracle-pack-").FullName;

    public string Work => Path.Join(Root, "work");

    public string ProgramPath => Path.Join(Root, "OracleProgram.cs");

    public string Out(string name = "out")
    {
        return Path.Join(Root, name);
    }

    public string InfoLine(string mode)
    {
        return $"10.0.x {mode}: sdk=10.0.405 rid=linux-musl-x64 generated=9 bytes=4 IL2xxx_IL3xxx_warnings=0";
    }

    public OraclePackWork Prepared(string mode, bool withLog = true, bool withTree = true)
    {
        Directory.CreateDirectory(Path.Join(Work, mode));
        File.WriteAllText(ProgramPath, Program);
        File.WriteAllText(Path.Join(Work, "gen.txt"), $"coverage: 1 branches\nmode: Table all 1 of 1\n{Counts}\n");
        File.WriteAllText(Path.Join(Work, mode, "output.txt"), "chain0\tresult0\nchain1\tresult1\n");
        Directory.CreateDirectory(Path.Join(Work, "off"));
        File.WriteAllText(Path.Join(Work, "off", "output.txt"), "chain0\tresult0\nchain1\tresult1\n");
        File.WriteAllText(Path.Join(Work, mode, "report.sarif"), "{\"version\":\"2.1.0\"}\n");
        File.WriteAllText(Path.Join(Work, OracleArtifacts.Alloc), AllocationLegFixture.Text);
        File.WriteAllText(Path.Join(Work, mode, "switch.txt"), "System.Linq.Enumerable.IsSizeOptimized=False\n");
        if (withLog)
        {
            File.WriteAllText(Path.Join(Work, "aot.log"), InfoLine(mode) + "\n");
        }

        if (withTree)
        {
            WriteTree(mode);
        }

        return this;
    }

    public ArtifactManifest Pack(string kind, string mode, string? output = null)
    {
        var identity = new ArtifactIdentity(kind, "10.0.x", mode, "3333");
        return OraclePacker.Pack(identity, Work, output ?? Out(), ProgramPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }
    }

    private void WriteTree(string mode)
    {
        foreach (var (path, content) in Tree)
        {
            var file = Path.Join(Work, mode, "gen", path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
        }
    }
}
