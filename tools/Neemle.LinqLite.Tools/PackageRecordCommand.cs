using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class PackageRecordCommand : ICommand
{
    public string Name => "package-record";

    public int Run(string[] args)
    {
        if (args.Length != 1 || !File.Exists(args[0]))
        {
            throw new ToolFailure("usage: package-record <nupkg>");
        }

        var nupkg = args[0];
        var hash = ArtifactDigest.Sha256(nupkg);
        var list = CycloneDxList.Render(PackageContents.Read(nupkg), hash);
        File.WriteAllText(Path.ChangeExtension(nupkg, ".cdx.json"), list);
        File.WriteAllText(nupkg + ".sha256", $"{hash}  {Path.GetFileName(nupkg)}\n");
        return 0;
    }
}
