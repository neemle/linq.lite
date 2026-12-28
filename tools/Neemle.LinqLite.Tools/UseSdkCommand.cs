using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class UseSdkCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "use-sdk";

    public int Run(string[] args)
    {
        return Execute(args, args.Length == 1 ? RepoRoot.Find() : "");
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 1 || !Regex.IsMatch(args[0], @"\A[0-9]+\.[0-9]+\.(x|[0-9]+)\z"))
        {
            (error ?? Console.Error).WriteLine("usage: use-sdk <channel>");
            return 2;
        }

        var version = Versioned(args[0]);
        var json = $"{{\"sdk\":{{\"version\":\"{version}\",\"rollForward\":\"latestFeature\"}}}}\n";
        File.WriteAllText(Path.Join(root, "global.json"), json);
        var call = new ProcessCall("dotnet", ["--version"]) { Inherited = true };
        return (run ?? ProcessCalls.Run)(call).ExitCode;
    }

    private static string Versioned(string channel)
    {
        var at = channel.IndexOf('x', StringComparison.Ordinal);
        return at < 0 ? channel : channel[..at] + "0" + channel[(at + 1)..];
    }
}
