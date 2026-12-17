using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record LegPlan(string Root, string Sdk, ShardSpec Shard, IReadOnlyList<string> Names, long Calls);
