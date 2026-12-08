using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

// The metadata scan of the layering tests and of the Runtime tests (tests/Layering.Tests and tests/Runtime.Tests link this file; it lives outside both so that a tree without the lock-file projects still builds the other): what an assembly references, read without loading it.
internal static class AssemblyScan
{
    // What a pure layer may not name, besides the assemblies it may not reference: namespaces, types and members whose use is a file, process, environment, clock or reflection effect.
    internal static bool Pure(string type, string? member) => ReflectionUse(type, member) || EffectUse(type, member);
    internal static bool ReflectionOnly(string type, string? member) => ReflectionUse(type, member);
    internal static bool ReflectionUse(string type, string? member) =>
        type.StartsWith("System.Reflection", StringComparison.Ordinal) && type != "System.Reflection.AssemblyMetadataAttribute" && !type.StartsWith("System.Reflection.Assembly", StringComparison.Ordinal) && !type.StartsWith("System.Reflection.Target", StringComparison.Ordinal)
        || type == "System.Activator" || type == "System.Object" && member == "GetType" || type == "System.Type" && member is "GetMethod" or "GetMethods" or "GetField" or "GetFields" or "GetProperty" or "GetProperties" or "GetInterfaces" or "GetMembers" or "GetConstructor" or "MakeGenericType";
    internal static bool EffectUse(string type, string? member) =>
        type.StartsWith("System.IO", StringComparison.Ordinal) && type is not ("System.IO.TextWriter" or "System.IO.StringWriter" or "System.IO.TextReader" or "System.IO.StringReader")
        || type is "System.Environment" or "System.Console" or "System.Diagnostics.Process" or "System.Diagnostics.Stopwatch" or "System.Threading.Thread" or "System.Threading.Tasks.Task" or "System.Guid" && member == "NewGuid"
        || type is "System.DateTime" or "System.DateTimeOffset" && member is "get_Now" or "get_UtcNow" or "get_Today";

    internal static List<string> Violations(string path, string[] allowedReferences, Func<string, string?, bool> banned, bool forbidLinq = false)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var found = new List<string>();
        foreach (var handle in reader.AssemblyReferences)
        {
            var name = reader.GetString(reader.GetAssemblyReference(handle).Name);
            var baseClassLibrary = name is "netstandard" or "mscorlib" || name.StartsWith("System.", StringComparison.Ordinal) || name == "System";
            if (!baseClassLibrary && !allowedReferences.Contains(name) || forbidLinq && name == "System.Linq") found.Add($"assembly reference {name}");
        }
        string FullName(EntityHandle handle) => handle.Kind switch
        {
            HandleKind.TypeReference => TypeName(reader.GetTypeReference((TypeReferenceHandle)handle)),
            HandleKind.TypeDefinition => string.Empty,
            _ => string.Empty,
        };
        string TypeName(TypeReference t) => reader.GetString(t.Namespace) is { Length: > 0 } ns ? ns + "." + reader.GetString(t.Name) : reader.GetString(t.Name);
        foreach (var handle in reader.TypeReferences)
        {
            var name = TypeName(reader.GetTypeReference(handle));
            if (banned(name, null)) found.Add($"type reference {name}");
        }
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            var type = FullName(member.Parent);
            var name = reader.GetString(member.Name);
            if (type.Length != 0 && banned(type, name)) found.Add($"member reference {type}.{name}");
        }
        return found;
    }


}
