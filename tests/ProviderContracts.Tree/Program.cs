using System.Linq.Expressions;
using System.Reflection;
using System.Xml.Linq;
using Linq.Lite.Contracts;
using Linq.Lite.Providers.InMemory;
using Linq.Lite.Providers.InMemory.Plans;

var checks = new (string Name, Action Run)[]
{
    ("references", References),
    ("validation", Validation)
};
var failed = 0;
var outcomes = new List<(string Name, string Outcome)>();
foreach (var (name, run) in checks)
{
    try { run(); outcomes.Add((name, "Passed")); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failed++; outcomes.Add((name, "Failed")); Console.Error.WriteLine($"FAIL {name}: {ex}"); }
}
Console.WriteLine("PROVIDER-ATTRIBUTION: NOT PROVEN (host provider attribution not verified)");
Console.WriteLine($"{(failed == 0 ? "Passed!" : "Failed!")}  - Failed: {failed}, Passed: {checks.Length - failed}, Skipped: 0, Total: {checks.Length}");
if (args.Length == 2 && args[0] == "--trx" && !string.IsNullOrWhiteSpace(args[1]))
{
    Directory.CreateDirectory(args[1]);
    new XDocument(new XElement("TestRun", new XElement("Results", outcomes.Select(o => new XElement("UnitTestResult", new XAttribute("testName", o.Name), new XAttribute("outcome", o.Outcome)))), new XElement("TestDefinitions", new XElement("UnitTest", new XAttribute("storage", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name + ".dll"))), new XElement("ResultSummary", new XAttribute("outcome", failed == 0 ? "Completed" : "Failed"), new XElement("Counters",
        new XAttribute("total", checks.Length), new XAttribute("executed", checks.Length),
        new XAttribute("passed", checks.Length - failed), new XAttribute("failed", failed),
        new XAttribute("error", 0), new XAttribute("timeout", 0), new XAttribute("aborted", 0), new XAttribute("notExecuted", 0)))))
        .Save(Path.Combine(args[1], "ProviderContracts.Tree.trx"));
}
if (failed != 0 || checks.Length == 0) return 1;
Console.WriteLine($"PASS {checks.Length} checks");
return 0;

static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
static void AllocationControls()
{
    int[] data = [1, 2, 3];
    var parameters = new ThresholdParameters(2);
    var sink = false;
    var query = data.AsQueryable().Where(x => x > parameters.Threshold);
    Require(query.Expression is MethodCallExpression, "tree control");
    var start = GC.GetAllocatedBytesForCurrentThread();
    for (var i = 0; i < 10000; i++) sink ^= data.AsQueryable().Where(x => x > parameters.Threshold).Any();
    var treeBytes = GC.GetAllocatedBytesForCurrentThread() - start;
    start = GC.GetAllocatedBytesForCurrentThread();
    for (var i = 0; i < 10000; i++) sink ^= Mutant(parameters.Threshold);
    var mutantBytes = GC.GetAllocatedBytesForCurrentThread() - start;
    Require(treeBytes > 0 && mutantBytes > 0, "allocation controls blind");
    GC.KeepAlive(sink);
    Console.WriteLine($"allocation controls: tree={treeBytes}, mutant={mutantBytes} bytes");
}
static bool Mutant(int threshold) => Expression.Constant(threshold).Value is int;
static void TreeEquivalence()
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
            Require(new InMemoryQueryable<int>(values).Where(x => x > threshold).Any() == expected, "tree mismatch");
        }
    var p = new ThresholdParameters(int.MinValue);
    Require(!WhereGreaterThanAnyPlan.Run(default, in p), "default context");
}
static void References()
{
    AllocationControls();
    TreeEquivalence();
    static HashSet<string> Names(Assembly assembly) => assembly.GetReferencedAssemblies().Select(x => x.Name!).ToHashSet();
    string[] forbidden = ["System.Linq", "System.Linq.Expressions", "System.Linq.Queryable"];
    foreach (var a in new[] { typeof(ICompiledScalarPlan<,,>).Assembly, typeof(WhereGreaterThanAnyPlan).Assembly })
        Require(!forbidden.Any(Names(a).Contains), $"forbidden reference in {a.GetName().Name}");
    foreach (var a in new[] { typeof(InMemoryQueryable<>).Assembly, Assembly.GetExecutingAssembly() })
        Require(Names(a).Contains("System.Linq.Expressions") && Names(a).Contains("System.Linq.Queryable"), $"reference control failed: {a.GetName().Name}");
    foreach (var t in new[] { typeof(WhereGreaterThanAnyPlan), typeof(ThresholdParameters), typeof(InMemoryContext<int>) })
    {
        Require(t.IsValueType, $"{t} is not value type");
        Require(!t.GetFields().Any(f => f.FieldType == typeof(object) || f.FieldType == typeof(object[])), "object field");
    }
    Require(!typeof(WhereGreaterThanAnyPlan).GetMethod("Execute")!.GetParameters().Any(p => p.ParameterType == typeof(object) || p.ParameterType == typeof(object[])), "object parameter");
}
static void Validation()
{
    var provider = new InMemoryQueryable<int>(new[] { 1 }).Provider;
    static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException($"Expected {typeof(T)}"); }
    Throws<ArgumentNullException>(() => provider.CreateQuery(null!));
    Throws<ArgumentNullException>(() => provider.CreateQuery<int>(null!));
    Throws<ArgumentNullException>(() => provider.Execute(null!));
    Throws<ArgumentNullException>(() => provider.Execute<bool>(null!));
    Throws<NotSupportedException>(() => provider.CreateQuery(Expression.Constant(1)));
    Throws<ArgumentException>(() => provider.CreateQuery<string>(Expression.Constant(new[] { 1 }.AsQueryable())));
    var root = new InMemoryQueryable<int>(new[] { 1, 2, 3 });
    var filtered = root.Where(x => x > 1);
    Require(filtered.SequenceEqual(new[] { 2, 3 }), "enumeration mismatch");
    Require(((InMemoryQueryable<int>)filtered).Context.Rows.Span.Length == 3, "root context lost");
    Throws<NotSupportedException>(() => provider.CreateQuery(filtered.Expression));
}
