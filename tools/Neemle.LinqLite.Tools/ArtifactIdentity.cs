using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ArtifactIdentity(
    [property: JsonRequired] string Kind,
    [property: JsonRequired] string Channel,
    [property: JsonRequired] string Mode,
    [property: JsonRequired] string Commit)
{
    [JsonIgnore]
    public string Slot => $"{Kind}/{Mode}";
}
