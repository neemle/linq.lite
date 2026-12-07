using System.Xml.Linq;
using Linq.Lite.Contracts;
using Linq.Lite.Providers.InMemory.Plans;

var checks = new (string Name, Action Run)[]
{
    ("equivalence", Equivalence),
    ("allocation", Allocation),
};
var failed = 0;
var outcomes = new List<(string Name, string Outcome)>();
foreach (var (name, run) in checks)
{
    try { run(); outcomes.Add((name, "Passed")); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failed++; outcomes.Add((name, "Failed")); Console.Error.WriteLine($"FAIL {name}: {ex}"); }
}
Console.WriteLine($"{(failed == 0 ? "Passed!" : "Failed!")}  - Failed: {failed}, Passed: {checks.Length - failed}, Skipped: 0, Total: {checks.Length}");
if (args.Length == 2 && args[0] == "--trx" && !string.IsNullOrWhiteSpace(args[1]))
{
    Directory.CreateDirectory(args[1]);
    new XDocument(new XElement("TestRun", new XElement("Results", outcomes.Select(o => new XElement("UnitTestResult", new XAttribute("testName", o.Name), new XAttribute("outcome", o.Outcome)))), new XElement("TestDefinitions", new XElement("UnitTest", new XAttribute("storage", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name + ".dll"))), new XElement("ResultSummary", new XAttribute("outcome", failed == 0 ? "Completed" : "Failed"), new XElement("Counters",
        new XAttribute("total", checks.Length), new XAttribute("executed", checks.Length),
        new XAttribute("passed", checks.Length - failed), new XAttribute("failed", failed),
        new XAttribute("error", 0), new XAttribute("timeout", 0), new XAttribute("aborted", 0), new XAttribute("notExecuted", 0)))))
        .Save(Path.Combine(args[1], "ProviderContracts.trx"));
}
if (failed != 0 || checks.Length == 0) return 1;
Console.WriteLine($"PASS {checks.Length} checks");
return 0;

static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
static void Equivalence()
{
    int[][] cases = [[], [0], [-1], [1], [int.MinValue, int.MaxValue], [-10, 0, 10]];
    int[] thresholds = [int.MinValue, -1, 0, 1, int.MaxValue];
    foreach (var values in cases)
        foreach (var threshold in thresholds)
        {
            var expected = values.Where(x => x > threshold).Any();
            var parameters = new ThresholdParameters(threshold);
            var plan = new WhereGreaterThanAnyPlan();
            Require(plan.Execute(new(values), in parameters) == expected, "plan mismatch");
        }
    var p = new ThresholdParameters(int.MinValue);
    Require(!WhereGreaterThanAnyPlan.Run(default, in p), "default context");
}
static bool Run<TPlan>(in TPlan plan, InMemoryContext<int> context, in ThresholdParameters parameters)
    where TPlan : struct, ICompiledScalarPlan<InMemoryContext<int>, ThresholdParameters, bool> => plan.Execute(context, in parameters);
static void Allocation()
{
    int[] data = [1, 2, 3];
    var context = new InMemoryContext<int>(data);
    var parameters = new ThresholdParameters(2);
    var plan = new WhereGreaterThanAnyPlan();
    var sink = false;
    for (var i = 0; i < 20000; i++) { sink ^= WhereGreaterThanAnyPlan.Run(context, in parameters); sink ^= Run(in plan, context, in parameters); }
    for (var window = 0; window < 3; window++)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10000; i++) sink ^= WhereGreaterThanAnyPlan.Run(context, in parameters);
        var direct = GC.GetAllocatedBytesForCurrentThread() - before;
        before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10000; i++) sink ^= Run(in plan, context, in parameters);
        var constrained = GC.GetAllocatedBytesForCurrentThread() - before;
        Require(direct == 0 && constrained == 0, $"plan allocation {direct}/{constrained}");
    }
    GC.KeepAlive(sink);
}
