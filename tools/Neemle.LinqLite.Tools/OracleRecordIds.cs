using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleRecordIds
{
    public static IReadOnlySet<string>? Whole(OracleGateInput input)
    {
        if (input.WholeGen is null)
        {
            return null;
        }

        var path = input.WholeIds;
        if (path is null || !File.Exists(path))
        {
            var named = (path ?? "not named").Safe();
            throw new ToolFailure($"FAIL the record id file of the unsharded generator is missing: {named}");
        }

        var lines = File.ReadAllLines(path);
        var ids = lines.ToHashSet(StringComparer.Ordinal);
        var records = OracleCounts.Records(OracleCounts.LastLine(File.ReadAllText(input.WholeGen)));
        if (ids.Count != lines.Length || lines.Length != records)
        {
            var held = $"{path.Safe()} holds {lines.Length} record ids, {ids.Count} of them distinct";
            throw new ToolFailure($"FAIL {held}, the unsharded generator printed {records} records");
        }

        return ids;
    }
}
