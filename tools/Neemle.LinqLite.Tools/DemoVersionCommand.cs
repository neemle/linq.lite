using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoVersionCommand(TextWriter? output = null, TextWriter? error = null) : ICommand
{
    private const string Prefix = "Neemle.LinqLite.";

    public string Name => "demo-version";

    public static string? Find(string root)
    {
        var folder = Path.Join(root, "artifacts");
        var packages = Directory.Exists(folder) ? Directory.GetFiles(folder, Prefix + "*.nupkg") : [];
        return packages.Length == 1 ? Path.GetFileNameWithoutExtension(packages[0])[Prefix.Length..] : null;
    }

    public int Run(string[] args)
    {
        return Execute(RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var version = Find(root);
        if (version is null)
        {
            (error ?? Console.Error).WriteLine("expected one Neemle.LinqLite nupkg in artifacts");
            return 2;
        }

        (output ?? Console.Out).WriteLine(version);
        return 0;
    }
}
