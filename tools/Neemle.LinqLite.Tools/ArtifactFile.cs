using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ArtifactFile(
    [property: JsonRequired] string Path,
    [property: JsonRequired] long Bytes,
    [property: JsonRequired] string Sha256);
