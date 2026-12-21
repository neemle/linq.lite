using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class Commands
{
    private static readonly ICommand[] All =
    [
        new InstrLegCommand(),
        new InstrGateCommand(),
        new TestShardCommand(),
        new TestGateCommand(),
        new PinsCommand(),
        new MeasureSweepCommand(),
        new AllocProbeCommand(),
        new BackgroundGcProbeCommand(),
    ];

    public static int Run(string[] args)
    {
        var command = args.Length == 0 ? null : All.FirstOrDefault(c => c.Name == args[0]);
        if (command is null)
        {
            var names = string.Join(", ", All.Select(c => c.Name));
            Console.Error.WriteLine($"usage: <command> [arguments]; commands: {names}");
            return 2;
        }

        try
        {
            return command.Run(args[1..]);
        }
        catch (ToolFailure failure)
        {
            Console.Error.WriteLine(failure.Message);
            return 1;
        }
    }
}
