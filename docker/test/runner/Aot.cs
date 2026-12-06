using System.Diagnostics;

namespace LinqRunner;

// LINQ-24 toolchain (its own decision, operator-initiated): the AOT proof image is built from docker/aot/Dockerfile (the one build recipe in the
// tree; it needs the network for apt and the NuGet packs, so it is never part of a stage), then the proof runs OFFLINE from that image id.
// This is the only runner code that may run `docker build`; the static scan of the stage code excludes this file and checks it separately.
internal static class Aot
{
    private const string ImageIdFile = "docker/aot/obj/image-id";

    internal static int Bootstrap(string root)
    {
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
            File.WriteAllText(Path.Combine(root, ImageIdFile), image + "\n");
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
