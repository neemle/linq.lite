using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

// A CycloneDX 1.6 JSON document: the package file as the described component, its assemblies as the components.
internal static class CycloneDxList
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public static string Render(
        (PackageComponent Package, IReadOnlyList<PackageComponent> Assemblies) contents,
        string packageSha256)
    {
        var document = new
        {
            bomFormat = "CycloneDX",
            specVersion = "1.6",
            version = 1,
            metadata = new { component = Component(contents.Package with { Sha256 = packageSha256 }) },
            components = contents.Assemblies.Select(Component).ToList(),
        };
        return JsonSerializer.Serialize(document, Indented) + "\n";
    }

    private static object Component(PackageComponent component) => new
    {
        type = "library",
        name = component.Name,
        version = component.Version,
        licenses = new[] { new { expression = component.Licence } },
        hashes = new[] { new { alg = "SHA-256", content = component.Sha256 } },
    };
}
