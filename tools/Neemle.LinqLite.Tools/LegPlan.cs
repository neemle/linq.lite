using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record LegPlan(ShardSpec Shard, IReadOnlyList<string> Names, long Calls);
