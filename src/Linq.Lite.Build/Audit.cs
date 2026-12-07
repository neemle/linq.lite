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
            // The previous output to invalidate (the MSBuild target passes its output assembly) goes with its PDB, as the intermediate assembly does.
            foreach (var previous in args.Skip(4).Select(Path.GetFullPath)) { stale.Add(previous); stale.Add(Path.ChangeExtension(previous, ".pdb")); }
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
            Validate(report);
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

    // A failed Strict audit must not leave an assembly a later build could take for a successful result (spec 12.3 step 9). Always exit 1.
    private static int Fail(IEnumerable<string> stale)
    {
        Invalidate(stale);
        return 1;
    }

    // Best effort and never throwing: one locked or missing path must not stop the others, and a failure to delete must not replace the diagnostic the caller is about to report.
    internal static void Invalidate(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { try { Console.Error.WriteLine($"warning LL9002: could not delete {path}: {ex.Message}"); } catch { } }
        }
    }

    // The report keeps what the source audit saw; the audit adds the final-assembly view. Uses whose operator no report site names are recorded as Fallback (Soft keeps them).
    // The inventory the audit certifies must be the one the rewrite wrote: a report of another shape (missing or wrong-kind fields) is not a zero-query build. Fails closed.
    internal static void Validate(JsonObject report)
    {
        static InvalidDataException Bad(string what) => new($"the build report is not valid: {what}");
        if (report["schema"] is not JsonValue schema || !schema.TryGetValue<int>(out var version) || version != 1) throw Bad("schema must be 1");
        if (report["mode"] is not JsonValue mode || !mode.TryGetValue<string>(out var modeName) || modeName is not ("Soft" or "Strict")) throw Bad("mode must be Soft or Strict");
        if (report["finalAudit"] is not JsonValue state || !state.TryGetValue<string>(out var stateName) || stateName is not ("pending" or "complete")) throw Bad("finalAudit must be pending or complete");
        if (report["queries"] is not JsonArray queries) throw Bad("queries must be an array");
        for (var i = 0; i < queries.Count; i++)
        {
            if (queries[i] is not JsonObject query) throw Bad($"queries[{i}] is not an object");
            foreach (var name in new[] { "location", "status", "reason", "allocation", "rule", "family" })
                if (query[name] is not JsonValue text || !text.TryGetValue<string>(out var value) || (value.Length == 0 && name != "reason")) throw Bad($"queries[{i}].{name} must be a string");
            if ((string)query["status"]! is not ("Compiled" or "Fallback" or "Baseline" or "Error")) throw Bad($"queries[{i}].status is not a known status");
            if (query["lambdas"] is { } lambdas && (lambdas is not JsonValue lambdaValue || !lambdaValue.TryGetValue<string>(out var lambdaText) || lambdaText is not ("none" or "inlined" or "delegate" or "partial" or "retried"))) throw Bad($"queries[{i}].lambdas must be none, inlined, delegate, partial or retried");
            foreach (var name in new[] { "operators", "clauses", "context" })
                if (query[name] is not JsonArray items || items.Any(item => item is not JsonValue element || !element.TryGetValue<string>(out _))) throw Bad($"queries[{i}].{name} must be an array of strings");
        }
    }

    private static void Record(JsonObject report, SortedSet<Use> uses, string assemblyName)
    {
        var queries = (JsonArray)report["queries"]!;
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
        // Every member of one declaring type shares the answer: decode and classify the parent once.
        var framework = new Dictionary<TypeReferenceHandle, string?>();
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var parent = (TypeReferenceHandle)member.Parent;
            if (!framework.TryGetValue(parent, out var typeName)) framework[parent] = typeName = FrameworkType(reader, parent);
            if (typeName != null) uses.Add(new Use(typeName, reader.GetString(member.Name)));
        }
        return uses;
    }

    // The name of the framework LINQ class a type reference denotes, or null. The cheap tests (scope kind, assembly name) come before the key is copied or hashed.
    private static string? FrameworkType(MetadataReader reader, TypeReferenceHandle handle)
    {
        var type = reader.GetTypeReference(handle);
        if (type.ResolutionScope.Kind != HandleKind.AssemblyReference) return null;
        var scope = reader.GetAssemblyReference((AssemblyReferenceHandle)type.ResolutionScope);
        var assemblyName = reader.GetString(scope.Name);
        if (!FrameworkLinq.Assemblies.Contains(assemblyName)) return null;
        var token = reader.GetBlobBytes(scope.PublicKeyOrToken);
        if ((scope.Flags & System.Reflection.AssemblyFlags.PublicKey) != 0) token = SHA1.HashData(token).TakeLast(8).Reverse().ToArray();
        var typeName = reader.GetString(type.Name);
        return FrameworkLinq.IsFramework(reader.GetString(type.Namespace), typeName, assemblyName, token) ? typeName : null;
    }
}
