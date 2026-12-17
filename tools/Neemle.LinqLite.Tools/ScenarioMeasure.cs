using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ScenarioMeasure(string Name, string Mark, IReadOnlyList<RunCount> Runs)
{
    [JsonIgnore]
    public bool Gated => Mark != "info";

    public long NetOf(string binary)
    {
        return Runs.Single(r => r.Binary == binary).Net;
    }

    public string NetsText()
    {
        return string.Join(' ', Runs.Select(r => r.Net));
    }
}
