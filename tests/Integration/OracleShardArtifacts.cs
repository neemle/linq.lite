using LinqLite.Oracle;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class OracleShardArtifacts : IDisposable
{
    public const string Channel = "10.0.x";
    public const string Commit = "3333333333333333333333333333333333333333";

    private readonly string work = Directory.CreateTempSubdirectory("oracle-shard-work-").FullName;

    public string Root { get; } = Directory.CreateTempSubdirectory("oracle-shard-gate-").FullName;

    public string WholeGen => Path.Join(work, "whole.txt");

    public static string Folder(string slot, int shard)
    {
        return slot.Replace('/', '-') + "-" + shard;
    }

    public string WholeIds => Path.Join(work, "whole-ids.txt");

    public void Whole(OracleGeneratorRun run)
    {
        File.WriteAllText(WholeGen, run.Printed);
        File.WriteAllText(WholeIds, run.Recorded);
    }

    public void Pack(
        string slot,
        int shard,
        OracleGeneratorRun run,
        IReadOnlyList<string> records,
        IReadOnlyList<string>? off = null)
    {
        var (kind, mode) = (slot.Split('/')[0], slot.Split('/')[1]);
        var folder = Path.Join(work, Folder(slot, shard));
        Directory.CreateDirectory(Path.Join(folder, mode));
        var program = Path.Join(folder, "OracleProgram.cs");
        Cli.Save(program, run.Source);
        File.WriteAllText(Path.Join(folder, "gen.txt"), run.Printed);
        Directory.CreateDirectory(Path.Join(folder, "off"));
        File.WriteAllLines(Path.Join(folder, "off", "output.txt"), off ?? records);
        var compact = kind == OracleArtifacts.AotCompact;
        var own = compact ? records.Select(r => r + " compact").ToList() : records;
        File.WriteAllLines(Path.Join(folder, mode, "output.txt"), own);
        var seen = $"{OracleArtifacts.Switch}={compact}\n";
        File.WriteAllText(Path.Join(folder, mode, OracleArtifacts.SwitchFile), seen);
        File.WriteAllText(Path.Join(folder, mode, "report.sarif"), "{}\n");
        File.WriteAllText(Path.Join(folder, OracleArtifacts.Alloc), AllocationLegFixture.Text);
        var info = $"{Channel} {mode}: sdk=10.0.405 IL2xxx_IL3xxx_warnings=0\n";
        File.WriteAllText(Path.Join(folder, "aot.log"), info);
        var identity = new ArtifactIdentity(kind, Channel, mode, Commit);
        OraclePacker.Pack(identity, folder, Packed(slot, shard), program);
    }

    public void Remove(string slot, int shard)
    {
        Directory.Delete(Packed(slot, shard), true);
    }

    public string? Jit(string? wholeGen, out string published)
    {
        var needs = """{"oracle-leg":{"result":"success"}}""";
        var folder = Path.Join(Root, OracleArtifacts.Jit);
        var input = new OracleGateInput(Channel, folder, Commit, needs, wholeGen, WholeIds);
        return Attempt(input, OracleJitGate.Run, out published);
    }

    public string? Aot(string? wholeGen, out string published)
    {
        var needs = """{"oracle":{"result":"success"},"oracle-aot-leg":{"result":"success"}}""";
        var input = new OracleGateInput(Channel, Root, Commit, needs, wholeGen, WholeIds);
        return Attempt(input, OracleAotGate.Run, out published);
    }

    public void Dispose()
    {
        Directory.Delete(work, true);
        Directory.Delete(Root, true);
    }

    private string Packed(string slot, int shard)
    {
        return Path.Join(Root, slot.Split('/')[0], Folder(slot, shard));
    }

    private static string? Attempt(
        OracleGateInput input,
        Action<OracleGateInput, Action<string>> gate,
        out string published)
    {
        var text = new System.Text.StringBuilder();
        try
        {
            gate(input, t => text.Append(t));
            return null;
        }
        catch (ToolFailure failure)
        {
            return failure.Message;
        }
        finally
        {
            published = text.ToString();
        }
    }
}
