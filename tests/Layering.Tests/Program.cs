using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

// The dependency direction of the layers (docs/design-stage-composition.md, 2.1 and 16.3), read from the metadata of the built assemblies:
//   Core     references nothing but the base class library;
//   Runtime  references nothing but the base class library;
//   Emit     references Core, Neemle.CSharpComposer and the base class library;
//   Roslyn   references Core, the Roslyn assemblies and the base class library.
// Core, Roslyn and Emit may run inside a compiler, so none of them touches the file system, the process, the environment, the clock or reflection: those uses belong to the tool. Runtime runs in the consumer's application and uses no
// reflection either. The check reads type and member references, so it needs no source scan. The planted-violation control builds an assembly that breaks every rule and requires the check to name each one.
var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "LinqLiteRoot").Value!;
var here = AppContext.BaseDirectory;
var checks = new (string Name, Action Run)[]
{
    ("core references only the base class library", () => Expect(Path.Combine(here, root + ".Core.dll"), [], Pure)),
    ("runtime references only the base class library", () => Expect(Path.Combine(here, root + ".dll"), [], ReflectionOnly)),
    ("emit references core and composer", () => Expect(Path.Combine(here, root + ".Emit.dll"), [root + ".Core", "Neemle.CSharpComposer"], Pure)),
    ("roslyn references core and roslyn", () => Expect(Path.Combine(here, root + ".Roslyn.dll"), [root + ".Core", "Microsoft.CodeAnalysis", "Microsoft.CodeAnalysis.CSharp"], Pure)),
    ("the check finds a planted violation", PlantedViolation),
};
var failed = 0;
var outcomes = new List<(string Name, string Outcome)>();
foreach (var (name, run) in checks)
{
    try { run(); outcomes.Add((name, "Passed")); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failed++; outcomes.Add((name, "Failed")); Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
Console.WriteLine($"{(failed == 0 ? "Passed!" : "Failed!")}  - Failed: {failed}, Passed: {checks.Length - failed}, Skipped: 0, Total: {checks.Length}");
if (args.Length == 2 && args[0] == "--trx" && !string.IsNullOrWhiteSpace(args[1]))
{
    Directory.CreateDirectory(args[1]);
    new XDocument(new XElement("TestRun", new XElement("Results", outcomes.Select(o => new XElement("UnitTestResult", new XAttribute("testName", o.Name), new XAttribute("outcome", o.Outcome)))), new XElement("TestDefinitions", new XElement("UnitTest", new XAttribute("storage", Assembly.GetExecutingAssembly().GetName().Name + ".dll"))), new XElement("ResultSummary", new XAttribute("outcome", failed == 0 ? "Completed" : "Failed"), new XElement("Counters",
        new XAttribute("total", checks.Length), new XAttribute("executed", checks.Length),
        new XAttribute("passed", checks.Length - failed), new XAttribute("failed", failed),
        new XAttribute("error", 0), new XAttribute("timeout", 0), new XAttribute("aborted", 0), new XAttribute("notExecuted", 0)))))
        .Save(Path.Combine(args[1], "Layering.Tests.trx"));
}
if (failed != 0 || checks.Length == 0) return 1;
Console.WriteLine($"PASS {checks.Length} checks");
return 0;

// What a pure layer may not name, besides the assemblies it may not reference: namespaces, types and members whose use is a file, process, environment, clock or reflection effect.
static bool Pure(string type, string? member) => ReflectionUse(type, member) || EffectUse(type, member);
static bool ReflectionOnly(string type, string? member) => ReflectionUse(type, member);
static bool ReflectionUse(string type, string? member) =>
    type.StartsWith("System.Reflection", StringComparison.Ordinal) && type != "System.Reflection.AssemblyMetadataAttribute" && !type.StartsWith("System.Reflection.Assembly", StringComparison.Ordinal) && !type.StartsWith("System.Reflection.Target", StringComparison.Ordinal)
    || type == "System.Activator" || type == "System.Object" && member == "GetType" || type == "System.Type" && member is "GetMethod" or "GetMethods" or "GetField" or "GetFields" or "GetProperty" or "GetProperties" or "GetInterfaces" or "GetMembers" or "GetConstructor" or "MakeGenericType";
static bool EffectUse(string type, string? member) =>
    type.StartsWith("System.IO", StringComparison.Ordinal) && type is not ("System.IO.TextWriter" or "System.IO.StringWriter" or "System.IO.TextReader" or "System.IO.StringReader")
    || type is "System.Environment" or "System.Console" or "System.Diagnostics.Process" or "System.Diagnostics.Stopwatch" or "System.Threading.Thread" or "System.Threading.Tasks.Task" or "System.Guid" && member == "NewGuid"
    || type is "System.DateTime" or "System.DateTimeOffset" && member is "get_Now" or "get_UtcNow" or "get_Today";

static List<string> Violations(string path, string[] allowedReferences, Func<string, string?, bool> banned)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var found = new List<string>();
    foreach (var handle in reader.AssemblyReferences)
    {
        var name = reader.GetString(reader.GetAssemblyReference(handle).Name);
        var baseClassLibrary = name is "netstandard" or "mscorlib" || name.StartsWith("System.", StringComparison.Ordinal) || name == "System";
        if (!baseClassLibrary && !allowedReferences.Contains(name)) found.Add($"assembly reference {name}");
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

static void Expect(string path, string[] allowedReferences, Func<string, string?, bool> banned)
{
    Require(File.Exists(path), $"{path} was not built next to the test");
    var violations = Violations(path, allowedReferences, banned);
    Require(violations.Count == 0, Path.GetFileName(path) + ": " + string.Join("; ", violations));
}

static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

// The positive control: an assembly written here that references an assembly outside every rule, a file type and a clock member. The check must report all three, or the rules above prove nothing.
static void PlantedViolation()
{
    var path = Path.Combine(Path.GetTempPath(), "linqlite-planted-" + Environment.ProcessId + ".dll");
    try
    {
        var metadata = new MetadataBuilder();
        metadata.AddModule(0, metadata.GetOrAddString("Planted.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(metadata.GetOrAddString("Planted"), new Version(1, 0, 0, 0), default, default, default, AssemblyHashAlgorithm.None);
        metadata.AddTypeDefinition(default, default, metadata.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        var corlib = metadata.AddAssemblyReference(metadata.GetOrAddString("System.Runtime"), new Version(10, 0, 0, 0), default, default, default, default);
        metadata.AddAssemblyReference(metadata.GetOrAddString("Microsoft.CodeAnalysis"), new Version(5, 0, 0, 0), default, default, default, default);
        metadata.AddTypeReference(corlib, metadata.GetOrAddString("System.IO"), metadata.GetOrAddString("File"));
        var dateTime = metadata.AddTypeReference(corlib, metadata.GetOrAddString("System"), metadata.GetOrAddString("DateTime"));
        var signature = new BlobBuilder();
        new BlobEncoder(signature).MethodSignature().Parameters(0, r => r.Void(), _ => { });
        metadata.AddMemberReference(dateTime, metadata.GetOrAddString("get_Now"), metadata.GetOrAddBlob(signature));
        var image = new BlobBuilder();
        var peBuilder = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.Dll), new MetadataRootBuilder(metadata), new BlobBuilder());
        peBuilder.Serialize(image);
        File.WriteAllBytes(path, image.ToArray());
        var found = Violations(path, [], Pure);
        Require(found.Any(v => v.StartsWith("assembly reference Microsoft.CodeAnalysis", StringComparison.Ordinal)), "the planted assembly reference was not found: " + string.Join("; ", found));
        Require(found.Any(v => v.Contains("System.IO.File", StringComparison.Ordinal)), "the planted file type was not found: " + string.Join("; ", found));
        Require(found.Any(v => v.Contains("System.DateTime.get_Now", StringComparison.Ordinal)), "the planted clock member was not found: " + string.Join("; ", found));
    }
    finally { File.Delete(path); }
}
