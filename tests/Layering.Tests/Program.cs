using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

// The dependency direction of the layers (docs/design-stage-composition.md, 2.1 and 16.3), read from the metadata of the built assemblies:
//   Core     references nothing but the base class library;
//   Emit     references Core, Neemle.CSharpComposer and the base class library;
//   Roslyn   references Core, the Roslyn assemblies and the base class library.
// Core, Roslyn and Emit may run inside a compiler, so none of them touches the file system, the process, the environment, the clock or reflection: those uses belong to the tool. (The Runtime assembly is checked by tests/Runtime.Tests, which links the same scan.) The check reads type and member references, so it needs no source scan. The planted-violation control builds an assembly that breaks every rule and requires the check to name each one.
var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "LinqLiteRoot").Value!;
var here = AppContext.BaseDirectory;
var checks = new (string Name, Action Run)[]
{
    ("core references only the base class library", () => Expect(Path.Combine(here, root + ".Core.dll"), [], AssemblyScan.Pure)),
    ("emit references core and composer", () => Expect(Path.Combine(here, root + ".Emit.dll"), [root + ".Core", "Neemle.CSharpComposer"], AssemblyScan.Pure)),
    ("roslyn references core and roslyn", () => Expect(Path.Combine(here, root + ".Roslyn.dll"), [root + ".Core", "Microsoft.CodeAnalysis", "Microsoft.CodeAnalysis.CSharp"], AssemblyScan.Pure)),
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

static void Expect(string path, string[] allowedReferences, Func<string, string?, bool> banned)
{
    Require(File.Exists(path), $"{path} was not built next to the test");
    var violations = AssemblyScan.Violations(path, allowedReferences, banned);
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
        var found = AssemblyScan.Violations(path, [], AssemblyScan.Pure);
        Require(found.Any(v => v.StartsWith("assembly reference Microsoft.CodeAnalysis", StringComparison.Ordinal)), "the planted assembly reference was not found: " + string.Join("; ", found));
        Require(found.Any(v => v.Contains("System.IO.File", StringComparison.Ordinal)), "the planted file type was not found: " + string.Join("; ", found));
        Require(found.Any(v => v.Contains("System.DateTime.get_Now", StringComparison.Ordinal)), "the planted clock member was not found: " + string.Join("; ", found));
    }
    finally { File.Delete(path); }
}
