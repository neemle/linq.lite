using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class ShardPlanCommand(ToolContext? context = null) : ICommand
{
    public string Name => "shard-plan";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: shard-plan <trx dir> <max count>");
        }

        var max = Maximum(args[1]);
        if (!Directory.Exists(args[0]))
        {
            throw new ToolFailure("the TRX directory does not exist");
        }

        var files = Directory.GetFiles(args[0], "*.trx", SearchOption.AllDirectories).Order().ToList();
        var runs = files.Select(TrxReader.Read).ToList();
        var ratio = ShardPlanner.Ratio(runs);
        var cases = runs.SelectMany(r => r.Cases).ToList();
        var output = (context ?? ToolContext.Process).Output;
        output.Write(PlanTable.Head(runs, ratio));
        foreach (var count in Enumerable.Range(1, max))
        {
            output.Write(PlanTable.Count(count, ShardPlanner.Plan(cases, ratio, count)));
        }

        return 0;
    }

    private static int Maximum(string text)
    {
        var number = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value);
        return number && value >= 1 ? value : throw new ToolFailure($"'{text.Safe()}' is not a count of at least 1");
    }
}
