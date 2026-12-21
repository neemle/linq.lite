using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record LegManifest(
    ShardSpec Shard,
    long Calls,
    LegHost Host,
    IReadOnlyList<string> Names,
    IReadOnlyList<ScenarioMeasure> Scenarios)
{
    [JsonIgnore]
    public int Index => Shard.Index;

    [JsonIgnore]
    public int Count => Shard.Count;

    [JsonIgnore]
    public string Valgrind => Host.Valgrind;

    [JsonIgnore]
    public string Cpu => Host.Cpu;
}
