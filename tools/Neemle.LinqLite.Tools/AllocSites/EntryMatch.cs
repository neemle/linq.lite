using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record EntryMatch(
    [property: JsonRequired] string Entry,
    [property: JsonRequired] Cell Cell);
