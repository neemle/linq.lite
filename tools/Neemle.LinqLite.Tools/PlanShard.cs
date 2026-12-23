using System;

namespace Neemle.LinqLite.Tools;

internal sealed record PlanShard(int Cases, TimeSpan Sum, TimeSpan Chain, string ChainClass, TimeSpan Predicted);
