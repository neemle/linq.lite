using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Over the gen files of the shards of a full run: each shard once, none covering, their records add up to the whole.
internal sealed class OracleSumsCommand(ToolContext? context = null) : ICommand
{
    public string Name => "oracle-sums";

    public int Run(string[] args)
    {
        if (args.Length != 2 || !int.TryParse(args[1], out var count) || count < 1)
        {
            throw new ToolUsage("usage: oracle-sums <directory of the gen files of the shards> <number of shards>");
        }

        var texts = Directory.Exists(args[0])
            ? Directory.GetFiles(args[0], OracleArtifacts.Gen, SearchOption.AllDirectories)
                .Select(File.ReadAllText)
                .ToList()
            : [];
        OracleGateChecks.Require(Misplaced(texts.Select(OracleShardLine.Read).ToList(), count));
        OracleGateChecks.Require(Narrowed(texts));
        var whole = texts.Select(OracleShardLine.ReadWholeRecords).Distinct().ToList();
        var records = texts.Sum(text => OracleCounts.Records(OracleCounts.LastLine(text)));
        if (whole.Count != 1 || records != whole[0])
        {
            var stated = string.Join(", ", whole);
            throw new ToolFailure($"FAIL the shards hold {records} records, the whole set holds {stated}");
        }

        var tool = context ?? ToolContext.Process;
        StepSummary.Publish($"{count} shards, {records} records, the whole set\n", tool);
        return 0;
    }

    private static IReadOnlyList<string> Misplaced(IReadOnlyList<ShardSpec?> found, int count)
    {
        var expected = Enumerable.Range(0, count).Select(index => new ShardSpec(index, count)).ToList();
        var problems = expected.Where(shard => found.Count(one => one == shard) != 1)
            .Select(shard => $"shard {OracleShardLine.Text(shard)} has not exactly one gen file")
            .ToList();
        if (found.Any(one => one is null || !expected.Contains(one)))
        {
            problems.Add($"a gen file is of no shard of {count}");
        }

        return problems;
    }

    private static IReadOnlyList<string> Narrowed(IReadOnlyList<string> texts)
    {
        return
        [
            .. texts.SelectMany(text => text.Split('\n'))
                .Where(line => line.StartsWith("mode: ", StringComparison.Ordinal)
                    && line.Contains(" covering ", StringComparison.Ordinal))
                .Distinct()
                .Select(line => $"a shard wrote a covering set: {line.TrimEnd().Safe()}"),
        ];
    }
}
