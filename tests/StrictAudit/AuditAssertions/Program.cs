using System.Text.Json.Nodes;

// Assertions on the final audit (src/Linq.Lite.Build/Audit.cs) without MSBuild. `report` rejects malformed reports, `controls` pins the metadata scan, the Soft record, the Strict
// failure and cleanup rules, `allocation` bounds the scan's per-row cost. Exit 0 and a PASS line, or exit 1 and the first FAIL.
if (args.Length != 1 || args[0] is not ("report" or "controls" or "allocation")) { Console.Error.WriteLine("usage: AuditAssertions report|controls|allocation"); return 2; }

var directory = Path.Combine(AppContext.BaseDirectory, "audit-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
try
{
    return args[0] switch { "allocation" => ScanAllocation.Check(directory), "report" => Reports(directory), _ => Controls(directory) };
}
catch (InvalidOperationException failure)
{
    Console.Error.WriteLine("FAIL: " + failure.Message);
    return 1;
}
finally
{
    try { MakeWritable(directory); Directory.Delete(directory, recursive: true); } catch (IOException) { }
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void MakeWritable(string directory)
{
    if (OperatingSystem.IsWindows()) return;
    foreach (var path in Directory.EnumerateDirectories(directory, "*", SearchOption.AllDirectories).Append(directory))
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
}

// Runs the audit and returns its exit code and what it wrote to stderr.
static (int Code, string Error) Audit_(params string[] arguments)
{
    var original = Console.Error;
    using var captured = new StringWriter();
    Console.SetError(captured);
    try { return (Audit.Run(arguments), captured.ToString()); }
    finally { Console.SetError(original); }
}

static string State(string reportPath) => File.Exists(reportPath) ? (JsonNode.Parse(File.ReadAllText(reportPath)) as JsonObject)?["finalAudit"]?.ToString() ?? "absent" : "removed";

static string[] Names(string assembly) => Audit.Scan(assembly).Select(use => use.Name).ToArray();

static int Reports(string directory)
{
    var assembly = Path.Combine(directory, "fixture.dll");
    var report = Path.Combine(directory, "report.json");
    const string query = """{"location":"a.cs:1","status":"Compiled","reason":"r","allocation":"GeneratedLoop","rule":"FUSED-LOOP","family":"sync","operators":["Enumerable.Where(x)"],"clauses":[],"context":[]}""";
    var invalid = new (string Name, string Json)[]
    {
        ("queries is a boolean", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":false}"""),
        ("queries is missing", """{"schema":1,"mode":"Strict","finalAudit":"pending"}"""),
        ("queries is an object", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":{}}"""),
        ("a query is not an object", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[1]}"""),
        ("schema is 2", """{"schema":2,"mode":"Strict","finalAudit":"pending","queries":[]}"""),
        ("schema is missing", """{"mode":"Strict","finalAudit":"pending","queries":[]}"""),
        ("mode is unknown", """{"schema":1,"mode":"Lax","finalAudit":"pending","queries":[]}"""),
        ("finalAudit is unknown", """{"schema":1,"mode":"Strict","finalAudit":"skipped","queries":[]}"""),
        ("a query has no status", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[{"location":"a.cs:1","reason":"r","allocation":"x","rule":"none","family":"sync","operators":[],"clauses":[],"context":[]}]}"""),
        ("a query status is unknown", query.Replace("\"Compiled\"", "\"Maybe\"").Insert(0, """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[""") + "]}"),
        ("a query has no operators", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[{"location":"a.cs:1","status":"Compiled","reason":"r","allocation":"x","rule":"none","family":"sync","clauses":[],"context":[]}]}"""),
        ("operators holds a number", """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[{"location":"a.cs:1","status":"Compiled","reason":"r","allocation":"x","rule":"none","family":"sync","operators":[1],"clauses":[],"context":[]}]}"""),
        ("the root is an array", "[]"),
    };
    foreach (var mode in new[] { "Strict", "Soft" })
        foreach (var (name, json) in invalid)
        {
            MetadataFixture.Write(assembly);
            File.WriteAllText(report, json);
            var result = Audit_(mode, assembly, report, "net10.0");
            var state = State(report);
            Require(result.Code == 1 && result.Error.Contains("LL9002", StringComparison.Ordinal) && state != "complete", $"{mode}: a report where {name} returned {result.Code}, finalAudit={state}, stderr={result.Error}");
            Require(File.Exists(assembly) == (mode == "Soft"), $"{mode}: a rejected report must {(mode == "Soft" ? "keep" : "delete")} the assembly");
        }
    // Valid inputs still pass: a pending report with and without queries, and an already completed one (the audit can run again on its own output).
    foreach (var json in new[] { """{"schema":1,"mode":"Strict","finalAudit":"pending","queries":[]}""", $$"""{"schema":1,"mode":"Soft","finalAudit":"pending","queries":[{{query}}]}""", """{"schema":1,"mode":"Soft","finalAudit":"complete","queries":[]}""" })
    {
        MetadataFixture.Write(assembly);
        File.WriteAllText(report, json);
        var result = Audit_("Soft", assembly, report, "net10.0");
        Require(result.Code == 0 && State(report) == "complete", $"a valid report was rejected: {json}\n{result.Error}");
        var queries = JsonNode.Parse(File.ReadAllText(report))!["queries"]!.AsArray();
        Require(queries.Count == (json.Contains("Where", StringComparison.Ordinal) ? 1 : 0), "the audit changed the number of recorded queries for a clean assembly");
    }
    Console.WriteLine("PASS: invalid inventory rejected in both modes, valid reports accepted");
    return 0;
}

static int Controls(string directory)
{
    var assembly = Path.Combine(directory, "fixture.dll");
    var report = Path.Combine(directory, "report.json");
    var previous = Path.Combine(directory, "previous.dll");
    var pdb = Path.Combine(directory, "fixture.pdb");
    const string empty = """{"schema":1,"mode":"Soft","finalAudit":"pending","queries":[]}""";
    MetadataFixture.Member Framework(string type, string member, bool fullKey = false, string assemblyName = "System.Linq") => MetadataFixture.Member.Framework(type, member, fullKey, assemblyName);

    // Identity: the full key and the token both name the framework, through a plain (non-generic, no MethodSpec) member reference.
    MetadataFixture.Write(assembly, [Framework("Enumerable", "Range", fullKey: true)]);
    Require(Names(assembly) is ["System.Linq.Enumerable.Range"], "a full-key, non-generic Range member reference was missed");
    MetadataFixture.Write(assembly, [Framework("Enumerable", "Range", fullKey: false)]);
    Require(Names(assembly) is ["System.Linq.Enumerable.Range"], "a token-key, non-generic Range member reference was missed");
    MetadataFixture.Write(assembly, [Framework("Enumerable", "Range"), Framework("Queryable", "Range", assemblyName: "System.Linq.Queryable"), Framework("ParallelEnumerable", "Range", assemblyName: "System.Linq.Parallel"), Framework("AsyncEnumerable", "Range", assemblyName: "System.Linq.AsyncEnumerable"), Framework("Enumerable", "Where", assemblyName: "System.Core")]);
    Require(string.Join(",", Names(assembly)) == "System.Linq.AsyncEnumerable.Range,System.Linq.Enumerable.Range,System.Linq.Enumerable.Where,System.Linq.ParallelEnumerable.Range,System.Linq.Queryable.Range", "not every framework LINQ class and assembly is recognised: " + string.Join(",", Names(assembly)));

    // Namesakes are not framework LINQ: another assembly, another key, another namespace, another class, a full key that hashes to another token.
    var framework = Framework("Enumerable", "Range");
    var wrongToken = (byte[])framework.Key.Clone(); wrongToken[0] ^= 1;
    var fullKey = Framework("Enumerable", "Range", fullKey: true);
    var wrongFullKey = (byte[])fullKey.Key.Clone(); wrongFullKey[^1] ^= 1;
    foreach (var (name, member) in new (string, MetadataFixture.Member)[]
    {
        ("an assembly of the project", framework with { Assembly = "MyLibrary" }),
        ("a framework assembly name with another key token", framework with { Key = wrongToken }),
        ("a framework assembly name with another full key", fullKey with { Key = wrongFullKey }),
        ("a namespace of the project", framework with { Namespace = "MyLibrary.Linq" }),
        ("a framework class outside the four", framework with { Type = "Lookup`2" }),
        ("an unsigned reference", framework with { Key = [0], FullKey = false }),
    })
    {
        MetadataFixture.Write(assembly, [member]);
        Require(Names(assembly).Length == 0, $"{name} was counted as framework LINQ");
    }

    // Soft keeps the build and records a reference no report site names as a final-assembly Fallback row; a reference a site already names adds none.
    MetadataFixture.Write(assembly, [Framework("Enumerable", "Range")]);
    File.WriteAllText(report, empty);
    var soft = Audit_("Soft", assembly, report, "net8.0");
    Require(soft.Code == 0 && File.Exists(assembly), "Soft rejected a reference");
    var completed = JsonNode.Parse(File.ReadAllText(report))!;
    var row = completed["queries"]!.AsArray().Single()!;
    Require(row["origin"]!.GetValue<string>() == "final-assembly" && row["status"]!.GetValue<string>() == "Fallback" && row["family"]!.GetValue<string>() == "sync" && row["operators"]![0]!.GetValue<string>() == "Enumerable.Range" && completed["finalAuditReferences"]!.GetValue<int>() == 1 && completed["finalAudit"]!.GetValue<string>() == "complete",
        "Soft did not record the assembly-only reference: " + completed);
    File.WriteAllText(report, """{"schema":1,"mode":"Soft","finalAudit":"pending","queries":[{"location":"a.cs:1","status":"Fallback","reason":"r","allocation":"ExternalUnknown","rule":"none","family":"sync","operators":["Enumerable.Range(int, int)"],"clauses":[],"context":[]}]}""");
    Require(Audit_("Soft", assembly, report, "net8.0").Code == 0 && JsonNode.Parse(File.ReadAllText(report))!["queries"]!.AsArray().Count == 1, "a reference a report site names was recorded a second time");
    MetadataFixture.Write(assembly, [Framework("Queryable", "Where", assemblyName: "System.Linq.Queryable")]);
    File.WriteAllText(report, empty);
    Audit_("Soft", assembly, report, "net10.0");
    Require(JsonNode.Parse(File.ReadAllText(report))!["queries"]!.AsArray().Single()!["family"]!.GetValue<string>() == "queryable", "the family of an assembly-only Queryable reference was not recorded");

    // Strict: a surviving reference is LL9002, the exit is 1 and the assembly, its PDB and the previous output are gone; the report is not completed.
    MetadataFixture.Write(assembly, [Framework("Enumerable", "Range", fullKey: true)]);
    var previousPdb = Path.ChangeExtension(previous, ".pdb");
    File.WriteAllText(report, empty); File.WriteAllText(previous, "prior output"); File.WriteAllText(previousPdb, "prior pdb"); File.WriteAllText(pdb, "pdb");
    var strict = Audit_("Strict", assembly, report, "net10.0", previous);
    Require(strict.Code == 1 && strict.Error.Contains("error LL9002", StringComparison.Ordinal) && strict.Error.Contains("System.Linq.Enumerable.Range", StringComparison.Ordinal), "Strict did not report Range as LL9002: " + strict.Error);
    Require(!File.Exists(assembly) && !File.Exists(pdb) && !File.Exists(previous) && !File.Exists(previousPdb) && State(report) != "complete", "Strict did not delete the assembly, its PDB, the previous output and its PDB");

    // Strict supports exactly net10.0; Soft accepts any. A clean assembly passes Strict on net10.0 and completes the report.
    foreach (var framework_ in new[] { "net8.0", "net9.0", "net10.0-windows", "NET10.0", "net10", "netstandard2.0", "" })
    {
        MetadataFixture.Write(assembly); File.WriteAllText(report, empty); File.WriteAllText(previous, "prior output");
        var tfm = Audit_("Strict", assembly, report, framework_, previous);
        Require(tfm.Code == 1 && tfm.Error.Contains("LL9003", StringComparison.Ordinal) && !File.Exists(assembly) && !File.Exists(previous), $"Strict accepted or kept outputs for target framework '{framework_}'");
        MetadataFixture.Write(assembly); File.WriteAllText(report, empty);
        Require(Audit_("Soft", assembly, report, framework_).Code == 0 && File.Exists(assembly), $"Soft refused target framework '{framework_}'");
    }
    MetadataFixture.Write(assembly); File.WriteAllText(report, empty);
    Require(Audit_("Strict", assembly, report, "net10.0").Code == 0 && State(report) == "complete" && File.Exists(assembly), "Strict refused a clean assembly on net10.0");

    // Unreadable input is a failure in both modes; Soft keeps the files, Strict deletes them.
    MetadataFixture.Write(assembly); File.WriteAllText(report, "{"); File.WriteAllText(previous, "prior output");
    var soft2 = Audit_("Soft", assembly, report, "net10.0", previous);
    Require(soft2.Code == 1 && soft2.Error.Contains("LL9002", StringComparison.Ordinal) && File.Exists(assembly) && File.Exists(previous), "Soft parse failure returned success or deleted outputs");
    var strict2 = Audit_("Strict", assembly, report, "net10.0", previous);
    Require(strict2.Code == 1 && !File.Exists(assembly) && !File.Exists(previous), "Strict parse failure did not invalidate outputs");
    Require(Audit_("Strict", Path.Combine(directory, "missing.dll"), report, "net10.0").Code == 1, "a missing assembly passed");

    // Cleanup is best effort: a path that cannot be deleted must not stop the others, replace the exit code or escape as an exception.
    if (!OperatingSystem.IsWindows())
    {
        var locked = Path.Combine(directory, "locked");
        Directory.CreateDirectory(locked);
        var stuck = Path.Combine(locked, "stuck.dll");
        var later = Path.Combine(directory, "later.dll");
        File.WriteAllText(stuck, "prior output"); File.WriteAllText(later, "prior output");
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        MetadataFixture.Write(assembly, [Framework("Enumerable", "Range")]); File.WriteAllText(report, empty);
        var guarded = Audit_("Strict", assembly, report, "net10.0", stuck, later);
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Require(guarded.Code == 1 && !File.Exists(assembly) && !File.Exists(later), "an undeletable path stopped the cleanup or changed the exit code");
        // The same through the rewrite-side helper: it never throws either.
        File.WriteAllText(later, "prior output");
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        Audit.Invalidate([stuck, Path.Combine(directory, "does-not-exist.dll"), later]);
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Require(!File.Exists(later), "Invalidate stopped at an undeletable path");
    }
    Console.WriteLine("PASS: metadata identity, Soft recording, Strict failure and cleanup, target framework rule");
    return 0;
}
