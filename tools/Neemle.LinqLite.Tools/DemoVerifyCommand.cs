namespace Neemle.LinqLite.Tools;

internal sealed class DemoVerifyCommand(ToolContext? context = null) : ICommand
{
    public string Name => "demo-verify";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: demo-verify <sdk> <dir>");
        }

        var tool = context ?? ToolContext.Process;
        var verified = DemoVerifier.Verify(args[1], args[0], DemoCommit.Read(tool));
        foreach (var binary in verified)
        {
            tool.Output.WriteLine($"verified {binary.Label} {binary.Bytes} bytes {binary.Path.Safe()}");
        }

        return 0;
    }
}
