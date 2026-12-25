using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record CellShape(
    [property: JsonRequired] string Root,
    [property: JsonRequired] ChainLayout Layout)
{
    [JsonIgnore]
    public bool Closed => Layout != ChainLayout.Generic;

    [JsonIgnore]
    public string Text => Root + ", " + Layout;
}
