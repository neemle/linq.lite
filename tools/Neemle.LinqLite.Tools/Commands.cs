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
        new UpstreamLinqCommand(),
        new NeedsGateCommand(),
        new ChannelsCommand(),
        new UseSdkCommand(),
        new CheckPackageCommand(),
        new DemoVersionCommand(),
        new CheckAotSizeCommand(),
        new UnitsTableCommand(),
        new PruneRunsCommand(),
        new CheckWorkflowCommand(),
        new StyleCommand(),
        new LintCommand(),
        new ConsumerCommand(),
        new DemoReportCommand(),
        new DemoJitCommand(),
        new OracleCommand(),
        new DemoAotCommand(),
        new OracleAotCommand(),
        new MeasureAllocCommand(),
        new DemoImageCommand(),
        new AddSwapCommand(),
        new InstallValgrindCommand(),
        new OracleWholeCommand(),
        new EmitForScanCommand(),
        new GoalVerdictCommand(),
        new PreCommitCommand(),
        new MeasureCompactCommand(),
        new StartupSourcesCommand(),
        new StartupCompareCommand(),
        new StartupCommand(),
        new OverlapCommand(),
        new StackCompareCommand(),
        new MeasureStackCommand(),
        new BuildCostsCommand(),
        new AotSmokeCommand(),
        new StrictLegCommand(),
        new StrictReportCommand(),
        new LedgerCheckCommand(),
        new DiagInlineCommand(),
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
        catch (ToolUsage usage)
        {
            error.WriteLine(usage.Message);
            return 2;
        }
    }
}
