using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

// Final audit of the emitted assembly (ARCHITECT decision f91c3aec on LINQ-13): `audit <Soft|Strict> <assembly> <report.json> <target-framework> [stale-file...]`.
// It reads the metadata of the compiled assembly (no Roslyn compilation, no code execution) and looks for member references whose parent type is one of the four framework
// LINQ classes (FrameworkLinq). Whoever wrote the call (a source tree the rewrite saw, a source generator, an unbound symbol) leaves the same reference, so this audit does
// not depend on the machinery it checks. A project's own type with the same name resolves to its own module and is not counted.
internal static class Audit
{
    internal sealed record Use(string Type, string Member)
    {
        internal string Name => "System.Linq." + Type + "." + Member;
    }

    internal static int Run(string[] args)
    {
        var strict = args.Length > 0 && args[0] == "Strict";
        var stale = new List<string>();
        try
        {
            if (args.Length < 4 || args[0] is not ("Soft" or "Strict")) { Console.Error.WriteLine("Usage: audit Soft|Strict assembly report.json target-framework [stale-file...]"); return 2; }
            var assembly = Path.GetFullPath(args[1]);
            var reportPath = Path.GetFullPath(args[2]);
            stale.Add(assembly);
            stale.Add(Path.ChangeExtension(assembly, ".pdb"));
            stale.AddRange(args.Skip(4).Select(Path.GetFullPath));
            // A Strict result is never produced from a configuration the audit cannot vouch for: LINQ resolved through a facade (netstandard, System.Core) is not seen by the identity rule.
            if (strict && args[3] != "net10.0")
            {
                Console.Error.WriteLine($"{assembly}: error LL9003: unsupported configuration: Strict supports the target framework net10.0 only (this build targets '{args[3]}')");
                return Fail(stale);
            }
            var uses = Scan(assembly);
            var report = JsonNode.Parse(File.ReadAllText(reportPath)) as JsonObject ?? throw new InvalidDataException("the build report is not a JSON object");
            if (strict && uses.Count != 0)
            {
                foreach (var use in uses) Console.Error.WriteLine($"{assembly}: error LL9002: final audit: the emitted assembly references {use.Name}; a framework LINQ use remains that the rewrite did not remove (generator output, an unbound symbol or an unlowered operator)");
                return Fail(stale);
            }
            Record(report, uses, Path.GetFileName(assembly));
            File.WriteAllText(reportPath, report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            return 0;
        }
        catch (Exception ex)
        {
            // Fail closed: an assembly or report that cannot be read is not a pass.
            Console.Error.WriteLine($"error LL9002: final audit failed closed: {ex.Message}");
            return strict ? Fail(stale) : 1;
        }
    }

    // A failed Strict audit must not leave an assembly a later build could take for a successful result (spec 12.3 step 9).
    private static int Fail(List<string> stale)
    {
        foreach (var path in stale) if (File.Exists(path)) File.Delete(path);
        return 1;
    }

    // The report keeps what the source audit saw; the audit adds the final-assembly view. Uses whose operator no report site names are recorded as Fallback (Soft keeps them).
    private static void Record(JsonObject report, SortedSet<Use> uses, string assemblyName)
    {
        var queries = report["queries"] as JsonArray ?? new JsonArray();
        for (var i = queries.Count - 1; i >= 0; i--) if (queries[i] is JsonObject q && (string?)q["origin"] == "final-assembly") queries.RemoveAt(i);
        var named = queries.OfType<JsonObject>().SelectMany(q => q["operators"] is JsonArray operators ? operators.Select(o => (string?)o ?? "") : []).ToHashSet(StringComparer.Ordinal);
        foreach (var use in uses)
        {
            if (named.Any(o => o.StartsWith(use.Type + "." + use.Member + "(", StringComparison.Ordinal))) continue;
            queries.Add(new JsonObject
            {
                ["location"] = assemblyName,
                ["status"] = "Fallback",
                ["reason"] = "not rewritten: origin outside the audited sources (generator output or unbound symbol)",
                ["allocation"] = "ExternalUnknown",
                ["rule"] = "none",
                ["family"] = FrameworkLinq.Family(use.Type),
                ["origin"] = "final-assembly",
                ["operators"] = new JsonArray(use.Type + "." + use.Member),
                ["clauses"] = new JsonArray(),
                ["context"] = new JsonArray(),
            });
        }
        report["queries"] = queries;
        report["audit"] = "final-assembly";
        report["finalAudit"] = "complete";
        report["finalAuditReferences"] = uses.Count;
    }

    internal static SortedSet<Use> Scan(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata) throw new BadImageFormatException($"{assemblyPath} is not a managed assembly");
        var reader = pe.GetMetadataReader();
        var uses = new SortedSet<Use>(Comparer<Use>.Create((a, b) => string.CompareOrdinal(a.Name, b.Name)));
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (type.ResolutionScope.Kind != HandleKind.AssemblyReference) continue;
            var scope = reader.GetAssemblyReference((AssemblyReferenceHandle)type.ResolutionScope);
            var token = reader.GetBlobBytes(scope.PublicKeyOrToken);
            if ((scope.Flags & System.Reflection.AssemblyFlags.PublicKey) != 0) token = SHA1.HashData(token).TakeLast(8).Reverse().ToArray();
            var typeName = reader.GetString(type.Name);
            if (FrameworkLinq.IsFramework(reader.GetString(type.Namespace), typeName, reader.GetString(scope.Name), token)) uses.Add(new Use(typeName, reader.GetString(member.Name)));
        }
        return uses;
    }
}
