namespace Neemle.LinqLite.Tools;

internal sealed class DemoPackCommand(ToolContext? context = null) : ICommand
{
    public string Name => "demo-pack";

    public int Run(string[] args)
    {
        if (args.Length is not (3 or 4))
        {
            throw new ToolFailure("usage: demo-pack <kind> <channel> <dir> [<demo-aot log>]");
        }

        var tool = context ?? ToolContext.Process;
        var log = args.Length == 4 ? args[3] : null;
        var manifests = DemoPacker.Pack(args[0], args[1], DemoCommit.Read(tool), args[2], log);
        foreach (var manifest in manifests)
        {
            var identity = manifest.Identity;
            var slot = $"{identity.Slot.Safe()} {identity.Channel.Safe()}";
            tool.Output.WriteLine($"{slot}: {manifest.Files.Count} files packed");
            foreach (var file in manifest.Files)
            {
                tool.Output.WriteLine($"  {file.Path.Safe()} {file.Bytes} bytes");
            }
        }

        return 0;
    }
}
