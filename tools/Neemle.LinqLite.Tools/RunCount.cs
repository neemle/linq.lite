using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record RunCount(string Binary, long Baseline, long Total)
{
    [JsonIgnore]
    public long Net => Total - Baseline;
}
