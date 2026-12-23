using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class DemoArtifactFixture : IDisposable
{
    public const string Channel = "11.0.x";
    public const string Commit = "3333333333333333333333333333333333333333";
    public const string Aot = "demo-aot";
    public const string Jit = "demo-jit";

    public DemoArtifactFixture()
    {
        foreach (var mode in new[] { "off", "on" })
        {
            Stage(Path.Join(Staged, Aot, mode), ("Demo", $"native {mode}"));
            Stage(
                Path.Join(Staged, Jit, mode),
                ("bin/Demo.dll", $"managed {mode}"),
                ("bin/Demo.runtimeconfig.json", "{}"),
                ("bin/nested/Helper.dll", $"helper {mode}"),
                ("output.txt", "not uploaded"),
                ("report.sarif", "not uploaded"));
        }

        DemoPacker.Pack(Aot, Channel, Commit, Path.Join(Staged, Aot), null);
        DemoPacker.Pack(Jit, Channel, Commit, Path.Join(Staged, Jit), null);
        Download(Aot);
        Download(Jit);
    }

    public string Root { get; } = Directory.CreateTempSubdirectory("demo-verify-").FullName;

    public string Staged { get; } = Directory.CreateTempSubdirectory("demo-staged-").FullName;

    public string FolderOf(string kind, string mode)
    {
        return Path.Join(Root, $"{kind}-{Channel}", mode);
    }

    public string FileOf(string kind, string mode, string name)
    {
        return Path.Join(FolderOf(kind, mode), name);
    }

    public string? Attempt(string? channel = null, string? commit = null)
    {
        try
        {
            DemoVerifier.Verify(Root, channel ?? Channel, commit ?? Commit);
            return null;
        }
        catch (ToolFailure failure)
        {
            return failure.Message;
        }
    }

    public void Rewrite(string kind, string mode, Func<ArtifactManifest, ArtifactManifest> change)
    {
        var folder = FolderOf(kind, mode);
        var manifest = ManifestFiles.ReadAll<ArtifactManifest>(folder, "manifest.json")[0];
        ManifestFiles.Write(folder, "manifest.json", change(manifest));
    }

    public void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Join(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose()
    {
        Directory.Delete(Root, true);
        Directory.Delete(Staged, true);
    }

    private static void Stage(string folder, params (string Name, string Content)[] files)
    {
        foreach (var (name, content) in files)
        {
            var path = Path.Join(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }
    }

    private void Download(string kind)
    {
        foreach (var mode in new[] { "off", "on" })
        {
            var source = Path.Join(Staged, kind, mode);
            var target = FolderOf(kind, mode);
            Directory.CreateDirectory(target);
            File.Copy(Path.Join(source, "manifest.json"), Path.Join(target, "manifest.json"));
            var main = kind == Aot ? "Demo" : "bin";
            if (kind == Aot)
            {
                File.Copy(Path.Join(source, main), Path.Join(target, main));
            }
            else
            {
                CopyFolder(Path.Join(source, main), Path.Join(target, main));
            }
        }
    }
}
