using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DemoVerifier
{
    public static IReadOnlyList<VerifiedBinary> Verify(string directory, string channel, string commit)
    {
        var problems = new List<string>();
        var placed = DemoPlacement.Place(LoadedArtifact.ReadAll(directory), directory, channel, commit, problems);
        if (problems.Count == 0)
        {
            placed.ToList().ForEach(a => DemoContents.Check(a, DemoPlacement.Where(a, directory), problems));
        }

        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems));
        }

        var binaries = placed.Select(Binary).ToList();
        binaries.Where(b => b.Kind == DemoArtifacts.Aot).ToList().ForEach(b => MakeExecutable(b.Path));
        return binaries;
    }

    private static VerifiedBinary Binary(LoadedArtifact artifact)
    {
        var identity = artifact.Manifest.Identity;
        var main = DemoArtifacts.MainFile(identity.Kind);
        var bytes = artifact.Manifest.Files.First(f => f.Path == main).Bytes;
        return new VerifiedBinary(identity.Kind, identity.Mode, artifact.PathOf(main), bytes);
    }

    private static void MakeExecutable(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            var executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
            File.SetUnixFileMode(path, File.GetUnixFileMode(path) | executable);
        }
    }
}
