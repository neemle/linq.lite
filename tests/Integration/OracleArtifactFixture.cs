using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class OracleArtifactFixture : IDisposable
{
    public const string Channel = "10.0.x";
    public const string Commit = "1111111111111111111111111111111111111111";
    public const string Healthy =
        """{"oracle":{"result":"success"},"oracle-aot-leg":{"result":"success"},"channels":{"result":"success"}}""";
    public const string JitOn = "oracle-jit/on";
    public const string AotOff = "oracle-aot/off";
    public const string AotOn = "oracle-aot/on";
    public const string CompactOff = "oracle-aot-compact/off";
    public const string CompactOn = "oracle-aot-compact/on";

    private readonly Dictionary<string, ArtifactManifest> manifests = [];

    public OracleArtifactFixture()
    {
        Slots.ToList().ForEach(Create);
    }

    public static IReadOnlyList<string> Slots { get; } = [JitOn, AotOff, AotOn, CompactOff, CompactOn];

    public static IReadOnlyList<string> Lines { get; } =
        Enumerable.Range(0, 6).Select(i => $"chain{i}\tresult{i}").ToList();

    // The compact System.Linq runs lambdas another number of times, so its records differ from the default ones.
    public static IReadOnlyList<string> Records(string slot)
    {
        var compact = slot is CompactOff or CompactOn;
        return compact ? Lines.Select(l => l + " compact").ToList() : Lines;
    }

    public static IReadOnlyDictionary<string, string> Tree { get; } =
        new Dictionary<string, string> { ["a.cs"] = "class A;", ["dir/b.cs"] = "class B;" };

    public string Root { get; } = Directory.CreateTempSubdirectory("oracle-gate-").FullName;

    public static string CountsLine => $"3 5 2 1 {Lines.Count}";

    public string FolderOf(string slot)
    {
        var parts = slot.Split('/');
        return Path.Join(Root, parts[0] == "oracle-jit" ? $"oracle-{Channel}" : $"{parts[0]}-{Channel}-{parts[1]}");
    }

    public (string Published, string? Failure) Attempt(string? needs = null)
    {
        var published = new StringBuilder();
        try
        {
            OracleAotGate.Run(Channel, Root, Commit, needs ?? Healthy, t => published.Append(t));
            return (published.ToString(), null);
        }
        catch (ToolFailure failure)
        {
            return (published.ToString(), failure.Message);
        }
    }

    public void Write(string slot, string name, string content)
    {
        File.WriteAllText(Path.Join(FolderOf(slot), name), content);
        Sign(slot);
    }

    public void Alter(string slot, string name, string content)
    {
        File.WriteAllText(Path.Join(FolderOf(slot), name), content);
    }

    public void CorruptManifest(string slot, Action<JsonObject> change)
    {
        var node = (JsonObject)JsonNode.Parse(JsonSerializer.Serialize(manifests[slot]))!;
        change(node);
        Alter(slot, "manifest.json", node.ToJsonString());
    }

    public void Delete(string slot, string name)
    {
        File.Delete(Path.Join(FolderOf(slot), name));
    }

    public void SetTree(string slot, IReadOnlyDictionary<string, string> files)
    {
        var index = files.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => Describe(f.Key, f.Value)).ToArray();
        Write(slot, "gen-index.json", JsonSerializer.Serialize(index));
    }

    public void Edit(string slot, Func<ArtifactManifest, ArtifactManifest> change)
    {
        manifests[slot] = change(manifests[slot]);
        Save(slot);
    }

    public static IReadOnlyDictionary<string, string> TreeWith(string path, string content)
    {
        return new Dictionary<string, string>(Tree) { [path] = content };
    }

    public static ArtifactManifest WithFact(ArtifactManifest manifest, string key, string? value)
    {
        var facts = manifest.Facts.Where(f => f.Key != key).ToDictionary(f => f.Key, f => f.Value);
        if (value is not null)
        {
            facts[key] = value;
        }

        return manifest with { Facts = facts };
    }

    public static string OutputWithoutFirstLine()
    {
        return string.Join('\n', Lines.Skip(1)) + "\n";
    }

    public void Rename(string slot, string folderName)
    {
        Directory.Move(FolderOf(slot), Path.Join(Root, folderName));
    }

    public void Duplicate(string slot, string folderName)
    {
        var target = Path.Join(Root, folderName);
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(FolderOf(slot)))
        {
            File.Copy(file, Path.Join(target, Path.GetFileName(file)));
        }
    }

    public void Remove(string slot)
    {
        Directory.Delete(FolderOf(slot), true);
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }
    }

    private static ArtifactFile Describe(string name, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new ArtifactFile(name, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    private void Create(string slot)
    {
        var (kind, mode) = (slot.Split('/')[0], slot.Split('/')[1]);
        var folder = FolderOf(slot);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Join(folder, "output.txt"), string.Join('\n', Records(slot)) + "\n");
        File.WriteAllText(Path.Join(folder, "gen.txt"), $"coverage: 1 emitter branches, 0 uncovered\n{CountsLine}\n");
        File.WriteAllText(Path.Join(folder, "gen.zip"), "zip of the tree");
        var program = Describe("p", "program").Sha256;
        var facts = new Dictionary<string, string> { ["program_sha256"] = program, ["counts"] = CountsLine };
        facts["size_optimized"] = kind == "oracle-aot-compact" ? "True" : "False";
        if (kind == "oracle-jit")
        {
            File.WriteAllText(Path.Join(folder, "report.sarif"), "{}\n");
            File.WriteAllText(Path.Join(folder, OracleArtifacts.Alloc), AllocationLegFixture.Text);
            File.WriteAllText(Path.Join(folder, "output-off.txt"), string.Join('\n', Lines) + "\n");
        }
        else
        {
            var info = $"{Channel} {mode}: sdk=10.0.405 rid=linux-musl-x64 generated=9 IL2xxx_IL3xxx_warnings=0";
            File.WriteAllText(Path.Join(folder, "aot.log"), info + "\n");
            facts["il_warnings"] = "0";
            facts["info"] = info;
        }

        manifests[slot] = new ArtifactManifest(new ArtifactIdentity(kind, Channel, mode, Commit), [], facts);
        SetTree(slot, Tree);
    }

    private void Sign(string slot)
    {
        var folder = FolderOf(slot);
        var all = Directory.GetFiles(folder).Select(Path.GetFileName);
        var names = all.Where(n => n != "manifest.json").Order(StringComparer.Ordinal);
        var files = names.Select(n => Describe(n!, File.ReadAllText(Path.Join(folder, n)))).ToList();
        manifests[slot] = manifests[slot] with { Files = files };
        Save(slot);
    }

    private void Save(string slot)
    {
        File.WriteAllText(Path.Join(FolderOf(slot), "manifest.json"), JsonSerializer.Serialize(manifests[slot]));
    }
}
