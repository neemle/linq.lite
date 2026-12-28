using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoReportCommand(TextWriter? output = null, TextWriter? error = null) : ICommand
{
    public string Name => "demo-report";

    public int Run(string[] args)
    {
        return Execute(args, args.Length == 2 ? RepoRoot.Find() : "");
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 2)
        {
            (error ?? Console.Error).WriteLine("usage: demo-report <on.sarif> <off.sarif>");
            return 2;
        }

        foreach (var report in args)
        {
            if (!File.Exists(report))
            {
                throw new ToolFailure($"demo report: no report {report}");
            }
        }

        return new DemoReport(root, error ?? Console.Error).Run(args[0], args[1], output ?? Console.Out);
    }
}
