using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ArtifactManifest(
    [property: JsonRequired] ArtifactIdentity Identity,
    [property: JsonRequired] IReadOnlyList<ArtifactFile> Files,
    [property: JsonRequired] IReadOnlyDictionary<string, string> Facts);
