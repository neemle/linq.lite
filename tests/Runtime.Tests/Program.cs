using System.Reflection;
using System.Xml.Linq;

// The tests of the Runtime assembly (the support types that emitted code calls). Each public Runtime type arrives with its tests in the PR that adds it. From the start the assembly owes two properties, which are checked on its metadata with the same
// scan as the layering test: it references no System.Linq (emitted code must not depend on what it replaces) and holds no reflection, activator or type-discovery reference (the ReflectionGate of the corpus bans them in what is shipped).
var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "LinqLiteRoot").Value!;
var runtimePath = Path.Combine(AppContext.BaseDirectory, root + ".dll");
var checks = new (string Name, Action Run)[]
{
    ("the runtime assembly has no reflection reference and no System.Linq reference", () =>
    {
        Require(File.Exists(runtimePath), runtimePath + " was not built next to the test");
        var found = AssemblyScan.Violations(runtimePath, [], AssemblyScan.ReflectionOnly, forbidLinq: true);
        Require(found.Count == 0, string.Join("; ", found));
    }),
    ("StageValues: every value is kept at its index, nulls included", StageValuesTests.KeepsEachValueAtItsIndex),
    ("StageValues: an empty array is not kept and reads back as an empty array", StageValuesTests.KeepsAnEmptyArrayAsNothingAndReadsItBack),
    ("StageValues: a run of 400 values is kept in order", StageValuesTests.KeepsEveryValueOfALongRun),
    ("StageValues: a null value is refused with its parameter name", StageValuesTests.NamesTheParameterOfANullValue),
    ("ArrayBuilder: collects across every growth boundary and returns exactly the items", ArrayBuilderTests.CollectsAcrossGrowth),
    ("ArrayBuilder: no item is the shared empty array and never a new one", ArrayBuilderTests.NoItemIsTheSharedEmptyArray),
    ("ArrayBuilder: extra room after the items", ArrayBuilderTests.ExtraRoom),
    ("ArrayBuilder: Dispose can be repeated, follows ToArray and leaves an empty builder", ArrayBuilderTests.RepeatedDispose),
    ("ArrayBuilder: the emitted shape with a finally block returns the buffer when the loop throws", ArrayBuilderTests.FinallyReturnsTheBuffer),
    ("ArrayBuilder: the pool keeps no reference after disposal", ArrayBuilderTests.PoolKeepsNoReference),
    ("ArrayBuilder: ToList has exactly the items and their number as capacity", ArrayBuilderTests.ToListHasExactlyTheItemsAndCapacity),
    ("ArrayBuilder: value tuples with references are kept in order", ArrayBuilderTests.TuplesKeepOrder),
    ("the scan reports a System.Linq reference and a reflection call (planted in this test assembly)", () =>
    {
        // This assembly uses LINQ and a type-discovery call on purpose; a scan that cannot see them proves nothing about the Runtime assembly.
        var self = Assembly.GetExecutingAssembly().Location;
        var found = AssemblyScan.Violations(self, [], AssemblyScan.ReflectionOnly, forbidLinq: true);
        Require(found.Any(v => v == "assembly reference System.Linq"), "System.Linq was not reported: " + string.Join("; ", found));
        Require(found.Any(v => v.Contains("System.Type.GetMethod", StringComparison.Ordinal)), "GetMethod was not reported: " + string.Join("; ", found));
        GC.KeepAlive(Planted());
    }),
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
        .Save(Path.Combine(args[1], "Runtime.Tests.trx"));
}
if (failed != 0 || checks.Length == 0) return 1;
Console.WriteLine($"PASS {checks.Length} checks");
return 0;

static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
// Never called with a result that matters: it only makes this assembly reference a type-discovery member.
static IEnumerable<MethodInfo?> Planted() => new[] { typeof(string).GetMethod("Trim", Type.EmptyTypes) }.Where(m => m == null);
