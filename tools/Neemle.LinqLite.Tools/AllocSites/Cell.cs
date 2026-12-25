using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record Cell(
    [property: JsonRequired] string Terminal,
    [property: JsonRequired] CellShape Shape)
{
    [JsonIgnore]
    public string Text => Terminal + " over " + Shape.Text;
}
