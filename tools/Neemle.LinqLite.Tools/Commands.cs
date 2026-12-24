using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class Commands
{
    private static readonly ICommand[] All =
    [
        new InstrLegCommand(),
        new InstrCompactCommand(),
        new DemoPackCommand(),
        new DemoVerifyCommand(),
        new GcModeCheckCommand(),
        new InstrGateCommand(),
        new TestShardCommand(),
        new TestGateCommand(),
        new ShardPlanCommand(),
        new PinsCommand(),
        new UnitsOverridesCommand(),
        new UnitsClassesCommand(),
        new OracleGateCommand(),
        new OraclePackCommand(),
        new OracleAotGateCommand(),
        new CodeScanSourcesCommand(),
        new ComplexityCommand(),
        new LayoutCommand(),
        new DockerBuildCommand(),
        new PackageRecordCommand(),
        new TimeCompareCommand(),
        new StartupSourcesCommand(),
        new StartupCompareCommand(),
    ];

    public static int Run(string[] args)
    {
        return Run(args, Console.Error);
    }

    public static int Run(string[] args, TextWriter error)
    {
        var command = args.Length == 0 ? null : All.FirstOrDefault(c => c.Name == args[0]);
        if (command is null)
        {
            var names = string.Join(", ", All.Select(c => c.Name));
            error.WriteLine($"usage: <command> [arguments]; commands: {names}");
            return 2;
        }

        try
        {
            return command.Run(args[1..]);
        }
        catch (ToolFailure failure)
        {
            error.WriteLine(failure.Message);
            return 1;
        }
    }
}
