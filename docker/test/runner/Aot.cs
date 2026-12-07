using System.Diagnostics;

namespace LinqRunner;

// LINQ-24 toolchain (its own decision, operator-initiated): the AOT proof image is built from docker/aot/Dockerfile (the one build recipe in the
// tree; it needs the network for apt and the NuGet packs, so it is never part of a stage), then the proof runs OFFLINE from that image id.
// This is the only runner code that may run `docker build`; the static scan of the stage code excludes this file and checks it separately.
internal static class Aot
{
    private const string ImageIdFile = "docker/aot/obj/image-id";

    // The image record is written on the host as the operator: no component of its path may be a symlink.
    private static string? LinkedComponent(string root)
    {
        var path = root;
        foreach (var part in new[] { "docker", "aot", "obj", "image-id" })
        {
            path = Path.Combine(path, part);
            if (new FileInfo(path).LinkTarget != null || new DirectoryInfo(path).LinkTarget != null) return path;
        }
        return null;
    }

    internal static int Bootstrap(string root)
    {
        if (LinkedComponent(root) is { } early) { Console.Error.WriteLine("runner: refusing to write the AOT image record through a symlink: " + early); return 1; }
        var dockerfile = Path.Combine(root, "docker", "aot", "Dockerfile");
        var iidFile = Path.Combine(Cli.TempBase(), "linq-aot-iid." + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var exe = DockerClient.Find();
            if (exe == null) { Console.Error.WriteLine("runner: docker client not found on PATH"); return 1; }
            // The Dockerfile arrives on stdin: the build context is empty, so no repository file can be copied into the image.
            var start = new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardInput = true };
            start.Environment.Clear();
            foreach (var name in new[] { "PATH", "HOME", "DOCKER_HOST", "DOCKER_CONTEXT", "DOCKER_CONFIG" })
                if (Environment.GetEnvironmentVariable(name) is { } value) start.Environment[name] = value;
            foreach (var arg in new[] { "build", "--iidfile", iidFile, "-" }) start.ArgumentList.Add(arg);
            using var process = Process.Start(start)!;
            process.StandardInput.Write(File.ReadAllText(dockerfile));
            process.StandardInput.Close();
            process.WaitForExit();
            if (process.ExitCode != 0) return process.ExitCode;
            var image = File.ReadAllText(iidFile).Trim();
            if (!image.StartsWith("sha256:", StringComparison.Ordinal)) { Console.Error.WriteLine("Unexpected image ID"); return 1; }
            Directory.CreateDirectory(Path.Combine(root, "docker", "aot", "obj"));
            if (LinkedComponent(root) is { } late) { Console.Error.WriteLine("runner: refusing to write the AOT image record through a symlink: " + late); return 1; }
            // A new file in the same directory, then a rename: the rename replaces a record that is itself a link instead of following it.
            var pending = Path.Combine(root, "docker", "aot", "obj", "image-id." + Guid.NewGuid().ToString("N")[..8]);
            using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write)) stream.Write(System.Text.Encoding.UTF8.GetBytes(image + "\n"));
            File.Move(pending, Path.Combine(root, ImageIdFile), true);
            Console.WriteLine("AOT image: " + image);
            return 0;
        }
        finally { try { File.Delete(iidFile); } catch (Exception) { } }
    }

    internal static int Proof(string root)
    {
        var idPath = Path.Combine(root, ImageIdFile);
        var image = File.Exists(idPath) ? File.ReadAllText(idPath).Trim() : string.Empty;
        if (!Core.IsImageId(image)) { Console.Error.WriteLine("runner: invalid AOT image id; run aot-bootstrap"); return 1; }
        var tool = Path.Combine(Cli.TempBase(), "linq-aot-tool." + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Directory.CreateDirectory(tool);
            File.WriteAllBytes(Path.Combine(tool, "AotProof.cs"), StaleBinary.Read("runner/tools/AotProof.cs")!);
            var argv = Core.ContainerArgv(image, [Core.Mount(root, "/source", true), Core.Mount(tool, "/tool", true)], ["dotnet", "run", "/tool/AotProof.cs"], false);
            return DockerClient.Stream(argv).Code;
        }
        finally { try { Directory.Delete(tool, true); } catch (Exception) { } }
    }
}
