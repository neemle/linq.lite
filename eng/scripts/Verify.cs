#:property PublishAot=false
#:property NuGetAudit=false
using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("expected repository root");
    var root = Path.GetFullPath(args[0]);
    var host = Path.Combine(root, "src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll");
    var fixture = Path.Combine(root, "tests/CompilerIntegration/Fixture");
    var artifacts = Path.Combine(root, "artifacts");
    var assertions = 0;
    var statuses = 0;
    void Assert(bool condition, string message = "assertion failed")
    {
        assertions++;
        if (!condition) throw new AssertionException(message);
    }
    (int ExitCode, string Stdout, string Stderr) ProcessDotnet(params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("could not start dotnet");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(stdout, stderr);
        return (process.ExitCode, stdout.Result, stderr.Result);
    }
    string Run(int expected, params string[] arguments)
    {
        var result = ProcessDotnet(arguments);
        statuses++;
        if (result.ExitCode != expected) throw new AssertionException($"dotnet exit {result.ExitCode}, expected {expected}\n{result.Stdout}\n{result.Stderr}");
        return result.Stdout;
    }
    string Build(string mode, string scenario = "supported")
    {
        var output = Path.Combine(artifacts, mode + "-" + scenario);
        Run(mode == "Strict" && scenario == "unsupported" ? 1 : 0, host, mode, fixture, output, scenario);
        return output;
    }
    string[] Lines(string s)
    {
        if (s.Length == 0) return [];
        const string separators = "\n\r\v\f\x1c\x1d\x1e\x85\u2028\u2029";
        var normalized = s.Replace("\r\n", "\n");
        var lines = normalized.Split(separators.ToCharArray());
        return separators.Contains(normalized[^1]) ? lines[..^1] : lines;
    }
    var baseline = Build("Baseline"); var soft = Build("Soft"); var strict = Build("Strict");
    var outputs = new[] { Lines(Run(0, Path.Combine(baseline, "Fixture.dll"))), Lines(Run(0, Path.Combine(soft, "Fixture.dll"))), Lines(Run(0, Path.Combine(strict, "Fixture.dll"))) };
    Assert(outputs[0].SkipLast(1).SequenceEqual(outputs[1].SkipLast(1)));
    Assert(outputs[0].SkipLast(1).SequenceEqual(outputs[2].SkipLast(1)));
    Assert(outputs[1][^1] == "allocation:0" && outputs[2][^1] == "allocation:0");
    Assert(outputs[0].Contains("null:source"));
    Assert(outputs[0].Contains("typed:True"));
    Assert(File.Exists(Path.Combine(strict, "Fixture.dll")));
    foreach (var output in new[] { soft, strict })
    {
        using var report = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "report.json")));
        var pocQueries = report.RootElement.GetProperty("queries").EnumerateArray().ToArray();
        Assert(pocQueries.Length >= 4 && pocQueries.All(q => q.GetProperty("status").GetString() == "Compiled"));
        Assert(File.Exists(Path.Combine(output, "Program.rewritten.cs")));
        Assert(File.Exists(Path.Combine(output, "GeneratedQueries.rewritten.cs")));
        var pdb = Run(0, host, "pdb", Path.Combine(output, "Fixture.pdb"));
        Assert(pdb.Contains("Program.cs:") && (pdb.Contains("GeneratedQueries.g.cs:") || pdb.Contains("GeneratedQueries.cs:")));
    }
    var old = File.ReadAllBytes(Path.Combine(soft, "report.json"));
    Build("Soft");
    Assert(old.SequenceEqual(File.ReadAllBytes(Path.Combine(soft, "report.json"))), "report is not deterministic");
    var softBad = Build("Soft", "unsupported"); var strictBad = Build("Strict", "unsupported");
    Assert(Run(0, Path.Combine(softBad, "Fixture.dll")).Contains("unknown provider"));
    Assert(File.ReadAllText(Path.Combine(softBad, "report.json")).Contains("Fallback"));
    if (File.Exists(Path.Combine(strictBad, "report.json"))) Assert(File.ReadAllText(Path.Combine(strictBad, "report.json")).Contains("Error"));
    Assert(!File.Exists(Path.Combine(strictBad, "Fixture.dll")));
    Console.WriteLine("PASS: differential results, null, allocation, generator, PDB documents, report determinism, provider modes, fail-closed Strict and stale output");
    Console.WriteLine($"baseline {outputs[0][^1]} optimized {outputs[1][^1]}");

    string CorpusBuild(string name, string mode, string scenario, bool expectSuccess = true)
    {
        var directory = Path.Combine(root, "tests/CompilerIntegration", name);
        var output = Path.Combine(artifacts, name.Replace('/', '-') + "-" + mode);
        var result = ProcessDotnet(host, mode, directory, output, scenario);
        statuses++;
        Assert((result.ExitCode == 0) == expectSuccess, $"{name} {mode}: exit {result.ExitCode}\n{result.Stdout}\n{result.Stderr}");
        if (expectSuccess)
            foreach (var filename in new[] { "Fixture.dll", "Fixture.pdb", "Fixture.runtimeconfig.json", "report.json" })
                Assert(File.Exists(Path.Combine(output, filename)), $"{name} {mode}: missing {filename}");
        else
            Assert(!Directory.EnumerateFileSystemEntries(output).Any(), $"{name} {mode}: Strict left output: {string.Join(", ", Directory.EnumerateFileSystemEntries(output))}");
        return output;
    }
    string[] CorpusOutput(string directory) => Lines(Run(0, Path.Combine(directory, "Fixture.dll")));
    (string[] Lines, long[] Allocations) SeparateAllocation(string[] lines) =>
        (lines.Where(line => !line.StartsWith("allocation:", StringComparison.Ordinal)).ToArray(),
         lines.Where(line => line.StartsWith("allocation:", StringComparison.Ordinal)).Select(line => long.Parse(line["allocation:".Length..], System.Globalization.CultureInfo.InvariantCulture)).ToArray());

    var corpus = new[] { CorpusBuild("Corpus", "Baseline", "supported"), CorpusBuild("Corpus", "Soft", "supported") };
    using var corpusReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(corpus[1], "report.json")));
    var queries = corpusReport.RootElement.GetProperty("queries").EnumerateArray().ToArray();
    var corpusDir = Path.Combine(root, "tests/CompilerIntegration/Corpus");
    var entries = new List<string>();
    foreach (var query in queries)
    {
        var location = query.GetProperty("location").GetString()!;
        var separator = location.LastIndexOf(':');
        var source = Path.Combine(corpusDir, location[..separator]);
        Assert(File.Exists(source), $"unexpected query location: {location}");
        var line = int.Parse(location[(separator + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        var shape = Lines(File.ReadAllText(source))[line - 1].Trim();
        entries.Add(location + " " + query.GetProperty("status").GetString() + " " + shape);
    }
    var compiled = queries.Count(q => q.GetProperty("status").GetString() == "Compiled");
    var fallback = queries.Count(q => q.GetProperty("status").GetString() == "Fallback");
    Console.WriteLine($"COVERAGE: compiled={compiled} fallback={fallback} of {queries.Length}");
    foreach (var query in queries.Where(q => q.GetProperty("status").GetString() == "Fallback"))
        Console.WriteLine("FALLBACK-REASON: " + query.GetProperty("location").GetString() + ": " + query.GetProperty("reason").GetString());
    Assert(compiled + fallback == queries.Length && queries.Length >= 80, corpusReport.RootElement.ToString());
    var corpusResults = corpus.Select(p => SeparateAllocation(CorpusOutput(p))).ToArray();
    Assert(corpusResults[0].Lines.SequenceEqual(corpusResults[1].Lines), "corpus differential output changed: " + string.Join(" || ", corpusResults[0].Lines.Zip(corpusResults[1].Lines, (plain, rewritten) => plain == rewritten ? null : "plain=" + plain + " rewritten=" + rewritten).Where(line => line != null)));
    Assert(corpusResults.All(result => result.Allocations.Length == 1), "expected one corpus allocation line per run");
    var baselineAllocation = corpusResults[0].Allocations[0];
    var softAllocation = corpusResults[1].Allocations[0];
    Console.WriteLine($"corpus allocation: baseline {baselineAllocation} soft {softAllocation}");
    Assert(softAllocation <= baselineAllocation, $"corpus allocation: baseline {baselineAllocation} soft {softAllocation}");

    var statusFile = Path.Combine(corpusDir, "expected-status.txt");
    var actualStatus = string.Join("\n", entries) + "\n";
    if (Environment.GetEnvironmentVariable("CORPUS_UPDATE_STATUS") == "1")
    {
        File.WriteAllText(statusFile, actualStatus);
        Console.WriteLine("STATUS TABLE BEGIN\n" + actualStatus + "STATUS TABLE END");
    }
    else
    {
        var expectedStatus = Lines(File.ReadAllText(statusFile));
        var actualLines = Lines(actualStatus);
        if (!expectedStatus.SequenceEqual(actualLines)) Console.WriteLine("STATUS TABLE ACTUAL BEGIN\n" + actualStatus + "STATUS TABLE ACTUAL END");
        for (var index = 0; index < Math.Max(expectedStatus.Length, actualLines.Length); index++)
        {
            var expected = index < expectedStatus.Length ? expectedStatus[index] : "<missing>";
            var actual = index < actualLines.Length ? actualLines[index] : "<missing>";
            Assert(expected == actual, $"corpus status changed at entry {index + 1}: expected {expected}; actual {actual}; engine owner: review and update expected-status.txt");
        }
    }
    var strictQueries = queries.Where(q => q.GetProperty("location").GetString()!.StartsWith("strict-set/", StringComparison.Ordinal)).ToArray();
    Assert(strictQueries.Length > 0, "strict-set must contain reported query sites");
    Assert(strictQueries.All(q => q.GetProperty("status").GetString() == "Compiled"), "strict-set contains non-Compiled query sites");
    var corpusStrict = CorpusBuild("Corpus/strict-set", "Strict", "supported");
    var strictBaseline = CorpusBuild("Corpus/strict-set", "Baseline", "supported");
    var strictResults = new[] { SeparateAllocation(CorpusOutput(strictBaseline)), SeparateAllocation(CorpusOutput(corpusStrict)) };
    Assert(strictResults[0].Lines.SequenceEqual(strictResults[1].Lines), "strict-set differential output changed");
    Assert(strictResults.All(result => result.Allocations.Length == 1), "expected one strict-set allocation line per run");
    Assert(strictResults[1].Allocations[0] <= strictResults[0].Allocations[0], "strict-set allocation increased");

    var badBaseline = CorpusBuild("CorpusUnsupported", "Baseline", "unsupported");
    var badSoft = CorpusBuild("CorpusUnsupported", "Soft", "unsupported");
    CorpusBuild("CorpusUnsupported", "Strict", "unsupported", expectSuccess: false);
    Assert(CorpusOutput(badBaseline).SequenceEqual(CorpusOutput(badSoft)), "unsupported corpus differential output changed");
    using var badReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(badSoft, "report.json")));
    var badQueries = badReport.RootElement.GetProperty("queries").EnumerateArray().ToArray();
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Fallback"), badReport.RootElement.ToString());
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Compiled"), badReport.RootElement.ToString());
    // The framework identity the planner compares (name and public key token) is read from the real assemblies of the pinned SDK, not remembered.
    {
        string Token(string path) => Convert.ToHexString(System.Reflection.AssemblyName.GetAssemblyName(path).GetPublicKeyToken() ?? []).ToLowerInvariant();
        var runtimeDirectory = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        var dotnetRoot = Path.GetFullPath(Path.Combine(runtimeDirectory, "..", "..", ".."));
        var implementation = Path.Combine(runtimeDirectory, "System.Linq.dll");
        var reference = Directory.EnumerateFiles(Path.Combine(dotnetRoot, "packs"), "System.Linq.dll", SearchOption.AllDirectories).FirstOrDefault(p => p.Contains("Microsoft.NETCore.App.Ref", StringComparison.Ordinal));
        var coreLib = Path.Combine(runtimeDirectory, "System.Private.CoreLib.dll");
        Console.WriteLine($"FRAMEWORK-KEY: System.Linq implementation={Token(implementation)} reference={(reference == null ? "missing" : Token(reference))} System.Private.CoreLib={Token(coreLib)}");
        Assert(reference != null && Token(implementation) == "b03f5f7f11d50a3a" && Token(reference) == "b03f5f7f11d50a3a", "System.Linq public key token differs from the one the planner compares");
    }
    // A project-defined System.Linq.Enumerable is the project's own code: identical output, and no query site may be rewritten.
    var ownBaseline = CorpusBuild("CorpusSourceDefined", "Baseline", "supported");
    var ownSoft = CorpusBuild("CorpusSourceDefined", "Soft", "supported");
    Assert(CorpusOutput(ownBaseline).SequenceEqual(CorpusOutput(ownSoft)), "source-defined System.Linq.Enumerable output changed");
    Assert(CorpusOutput(ownSoft).Contains("minby:7") && CorpusOutput(ownSoft).Contains("explicit:7"), "source-defined System.Linq.Enumerable was not called: " + string.Join("|", CorpusOutput(ownSoft)));
    using var ownReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ownSoft, "report.json")));
    Assert(!ownReport.RootElement.GetProperty("queries").EnumerateArray().Any(q => q.GetProperty("status").GetString() == "Compiled"), "a project-defined LINQ call was compiled: " + ownReport.RootElement);
    // Generators are sources for the planner but still LINQ for the Strict audit (FR-013): Soft runs them unchanged, Strict reports LL9002 for each use.
    foreach (var (name, expectedUses) in new[] { ("CorpusStrictRange", 4), ("CorpusStrictRangeGroup", 1) })
    {
        var generatorBaseline = CorpusBuild(name, "Baseline", "supported");
        var generatorSoft = CorpusBuild(name, "Soft", "supported");
        Assert(CorpusOutput(generatorBaseline).SequenceEqual(CorpusOutput(generatorSoft)), name + " Soft output changed");
        var generatorStrict = ProcessDotnet(host, "Strict", Path.Combine(root, "tests/CompilerIntegration", name), Path.Combine(artifacts, name + "-Strict"), "supported");
        var audit = Lines(generatorStrict.Stderr).Where(line => line.Contains("LL9002", StringComparison.Ordinal)).ToArray();
        Assert(generatorStrict.ExitCode != 0 && audit.Length == expectedUses, $"{name} Strict: exit {generatorStrict.ExitCode}, {audit.Length} LL9002 lines, expected {expectedUses}\n{generatorStrict.Stdout}\n{generatorStrict.Stderr}");
    }
    Run(0, "build", Path.Combine(root, "tests/ProviderContracts/ProviderContracts.csproj"));
    Run(0, "build", Path.Combine(root, "tests/ProviderContracts.Tree/ProviderContracts.Tree.csproj"));
    Run(0, "build", Path.Combine(root, "tests/ConsumerSample/ConsumerSample.csproj"));
    // Efficiency evidence: the same program built as plain LINQ and rewritten by the host (Release, exact allocation, indicative time).
    Run(0, "build", "-c", "Release", Path.Combine(root, "tests/Measure/Measure.csproj"));
    Run(0, "build", "-c", "Release", Path.Combine(root, "tests/MeasureBaseline/MeasureBaseline.csproj"));
    using (var measureReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "tests/Measure/obj/Release/net10.0/linqlite/report.json"))))
    {
        var sites = measureReport.RootElement.GetProperty("queries").EnumerateArray().Select(q => q.GetProperty("status").GetString()).ToArray();
        Assert(sites.Length > 0 && sites.All(s => s == "Compiled"), "measurement program contains a non-compiled site: " + string.Join(",", sites));
    }
    Dictionary<string, (long Bytes, double Ns, string Check)> ParseMeasure(string text) => Lines(text).Where(l => l.StartsWith("MEASURE ", StringComparison.Ordinal))
        .Select(l => l.Split(' ')).ToDictionary(p => p[1], p => (long.Parse(p[2]["bytes/op=".Length..], System.Globalization.CultureInfo.InvariantCulture), double.Parse(p[3]["ns/op=".Length..], System.Globalization.CultureInfo.InvariantCulture), p[4]));
    var plainMeasure = ParseMeasure(Run(0, Path.Combine(root, "tests/MeasureBaseline/bin/Release/net10.0/MeasureBaseline.dll")));
    var rewrittenMeasure = ParseMeasure(Run(0, Path.Combine(root, "tests/Measure/bin/Release/net10.0/Measure.dll")));
    Assert(plainMeasure.Count >= 25 && plainMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(rewrittenMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal)), "measurement fixtures differ");
    Console.WriteLine("EFFICIENCY fixture | plain bytes/op | generated bytes/op | plain ns/op | generated ns/op | speedup");
    foreach (var name in plainMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal))
    {
        var plain = plainMeasure[name];
        var generated = rewrittenMeasure[name];
        Console.WriteLine($"EFFICIENCY {name} | {plain.Bytes} | {generated.Bytes} | {plain.Ns:F0} | {generated.Ns:F0} | {plain.Ns / Math.Max(generated.Ns, 1):F2}x");
        Assert(plain.Check == generated.Check, $"measurement result differs for {name}: {plain.Check} vs {generated.Check}");
        Assert(generated.Bytes <= plain.Bytes, $"generated code allocates more than plain LINQ for {name}: {generated.Bytes} > {plain.Bytes}");
    }
    foreach (var name in new[] { "where-select-sum", "where-count", "count-predicate", "any-predicate", "first-predicate", "last-predicate", "min-max", "select-average", "takewhile-count", "skip-take-sum", "aggregate", "minby-array", "maxby-items" })
        Assert(rewrittenMeasure[name].Bytes == 0, $"scalar fixture {name} must be allocation-free in generated code, got {rewrittenMeasure[name].Bytes} bytes/op");
    var assemblyPaths = new[] { "Linq.Lite", "Linq.Lite.Contracts", "Linq.Lite.Providers.InMemory.Plans", "Linq.Lite.Providers.InMemory" }
        .Select(name => Directory.EnumerateFiles(Path.Combine(root, "tests"), name + ".dll", SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("/bin/Debug/net10.0/", StringComparison.Ordinal))
            ?? throw new AssertionException("missing shipped assembly " + name)).ToArray();
    const string treeName = "Linq.Lite.Providers.InMemory.Tree";
    foreach (var path in assemblyPaths)
        Assert(!ReflectionGate.ReferencesAssembly(path, treeName), $"controlled assembly depends on excluded tree assembly: {path}");
    var treePath = Path.Combine(root, "tests/ProviderContracts.Tree/bin/Debug/net10.0", treeName + ".dll");
    Assert(File.Exists(treePath), "missing excluded tree assembly");
    var treeBanned = ReflectionGate.ScanAssembly(treePath);
    Console.WriteLine($"REFLECTION-GATE EXCLUDED: {treeName}: JIT-only IQueryable compatibility uses Expression/Queryable; banned-references={treeBanned}");
    Assert(treeBanned == 0, "tree assembly contains banned reflection member discovery");
    var banned = assemblyPaths.Sum(ReflectionGate.ScanAssembly);
    var generatedFiles = Directory.EnumerateFiles(artifacts, "*.rewritten.cs", SearchOption.AllDirectories)
        .Concat(Directory.EnumerateFiles(Path.Combine(root, "tests/ConsumerSample/obj"), "*.rewritten.cs", SearchOption.AllDirectories)).ToArray();
    Assert(generatedFiles.Length > 0, "no rewritten sources found");
    banned += generatedFiles.Sum(ReflectionGate.ScanSource);
    Console.WriteLine($"REFLECTION-GATE: scanned={assemblyPaths.Length} banned-references={banned}");
    Assert(banned == 0, "reflection gate found banned references");

    var mutant = Path.Combine(Path.GetTempPath(), "linqlite-reflection-mutant-" + Guid.NewGuid().ToString("N"));
    try
    {
        Directory.CreateDirectory(mutant);
        File.WriteAllText(Path.Combine(mutant, "Mutant.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(mutant, "Mutant.cs"), "public class Mutant { public object M() => typeof(string).GetMethod(\"ToString\"); }");
        Run(0, "build", Path.Combine(mutant, "Mutant.csproj"));
        var mutantBanned = ReflectionGate.ScanAssembly(Path.Combine(mutant, "bin/Debug/net10.0/Mutant.dll"));
        Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL: banned-references={mutantBanned}");
        Assert(mutantBanned > 0, "reflection gate failed to catch mutant");
    }
    finally { Directory.Delete(mutant, true); }
    Console.WriteLine("PASS: corpus differential output, status table, Strict set and rejection, allocation");
    Console.WriteLine($"verify: {assertions} assertions, {statuses} process-status checks");
    return 0;
}
catch (AssertionException e) { Console.Error.WriteLine("AssertionError: " + e.Message); return 1; }
catch (Exception e) { Console.Error.WriteLine("Error: " + e); return 1; }

sealed class AssertionException(string message) : Exception(message);

static class ReflectionGate
{
    // SDK-generated assembly identity attributes only; none perform member discovery.
    private static readonly HashSet<string> AssemblyAttributes = new(StringComparer.Ordinal)
    {
        "AssemblyCompanyAttribute", "AssemblyConfigurationAttribute", "AssemblyFileVersionAttribute",
        "AssemblyInformationalVersionAttribute", "AssemblyProductAttribute", "AssemblyTitleAttribute",
        "AssemblyVersionAttribute", "AssemblyMetadataAttribute"
    };
    private static readonly HashSet<string> TypeDiscovery = new(StringComparer.Ordinal)
    {
        "GetType", "MakeGenericType", "GetMethod", "GetMethods", "GetField", "GetFields", "GetProperty", "GetProperties",
        "InvokeMember", "GetInterfaces", "GetInterface", "GetGenericTypeDefinition", "GetGenericArguments",
        "GetMember", "GetMembers", "GetConstructor", "GetConstructors", "GetNestedType", "GetNestedTypes"
    };
    private static bool Banned(string type, string member) =>
        (type.StartsWith("System.Reflection.", StringComparison.Ordinal) &&
         !(member == ".ctor" && AssemblyAttributes.Contains(type["System.Reflection.".Length..]))) ||
        type == "System.Activator" ||
        (type == "System.Object" && member == "GetType") ||
        (type == "System.Type" && TypeDiscovery.Contains(member)) ||
        (type.StartsWith("System.Linq.Expressions.", StringComparison.Ordinal) && member == "Compile") ||
        type.StartsWith("Microsoft.CSharp.RuntimeBinder.", StringComparison.Ordinal) ||
        (type is "System.Delegate" or "System.MulticastDelegate" && member == "DynamicInvoke");

    public static bool ReferencesAssembly(string path, string name)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return reader.AssemblyReferences.Any(handle => reader.GetString(reader.GetAssemblyReference(handle).Name) == name);
    }

    public static int ScanAssembly(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var count = 0;
        foreach (var handle in reader.MemberReferences)
        {
            var reference = reader.GetMemberReference(handle);
            var type = TypeName(reader, reference.Parent);
            var member = reader.GetString(reference.Name);
            if (!Banned(type, member)) continue;
            Console.Error.WriteLine($"REFLECTION-GATE: {path}: {type}::{member}");
            count++;
        }
        return count;
    }

    private static string TypeName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference((TypeReferenceHandle)handle);
            return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
        }
        if (handle.Kind == HandleKind.TypeSpecification)
            return reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(new TypeNames(), (object?)null);
        return "";
    }

    public static int ScanSource(string path)
    {
        var text = File.ReadAllText(path);
        // Namespace imports and SDK-generated identity annotations do not perform reflection.
        text = Regex.Replace(text, @"(?m)^\s*(?:global\s+)?using\s+System\.Reflection\s*;\s*$", "");
        text = Regex.Replace(text, @"\[assembly:\s*(?:global::)?System\.Reflection\.Assembly(?:Company|Configuration|FileVersion|InformationalVersion|Product|Title|Version|Metadata)Attribute\([^\r\n]*\)\]", "");
        var pattern = @"\b(?:System\s*\.\s*Reflection|System\s*\.\s*Activator|Activator\s*\.|(?:Assembly|MethodInfo|PropertyInfo|FieldInfo|ConstructorInfo|BindingFlags)\s*\.|dynamic\b|(?:GetType|MakeGenericType|MakeGenericMethod|GetMethod|GetMethods|GetField|GetFields|GetProperty|GetProperties|InvokeMember|GetInterfaces|GetGenericTypeDefinition|GetGenericArguments|DynamicInvoke|Compile)\s*\()";
        var count = Regex.Matches(text, pattern).Count;
        foreach (Match match in Regex.Matches(text, pattern)) Console.Error.WriteLine($"REFLECTION-GATE: {path}: {text.Substring(Math.Max(0, match.Index - 50), Math.Min(text.Length - Math.Max(0, match.Index - 50), 160))}");
        return count;
    }

    private sealed class TypeNames : ISignatureTypeProvider<string, object?>
    {
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => TypeName(reader, handle);
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => "";
        public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) => TypeName(reader, handle);
        public string GetGenericInstantiation(string genericType, System.Collections.Immutable.ImmutableArray<string> arguments) => genericType;
        public string GetArrayType(string elementType, ArrayShape shape) => elementType;
        public string GetByReferenceType(string elementType) => elementType;
        public string GetPointerType(string elementType) => elementType;
        public string GetSZArrayType(string elementType) => elementType;
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
        public string GetPinnedType(string elementType) => elementType;
        public string GetGenericMethodParameter(object? context, int index) => "";
        public string GetGenericTypeParameter(object? context, int index) => "";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "";
        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => "";
    }
}
