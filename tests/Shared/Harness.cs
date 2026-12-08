using System.Reflection;
using System.Xml.Linq;

// The runner of the unit test executables (Core.Tests, Emit.Tests): runs the named checks, prints PASS/FAIL, and writes the TRX file the unit verdict reads when the VSTest target passes --trx. A run of no check fails.
internal static class Harness
{
    internal static int Run(string[] args, string trxName, IReadOnlyList<(string Name, Action Check)> checks)
    {
        var failed = 0;
        var outcomes = new List<(string Name, string Outcome)>();
        foreach (var (name, check) in checks)
        {
            try { check(); outcomes.Add((name, "Passed")); Console.WriteLine($"PASS {name}"); }
            catch (Exception ex) { failed++; outcomes.Add((name, "Failed")); Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
        }
        Console.WriteLine($"{(failed == 0 ? "Passed!" : "Failed!")}  - Failed: {failed}, Passed: {checks.Count - failed}, Skipped: 0, Total: {checks.Count}");
        if (args.Length == 2 && args[0] == "--trx" && !string.IsNullOrWhiteSpace(args[1])) WriteTrx(args[1], trxName, outcomes, failed);
        return failed != 0 || checks.Count == 0 ? 1 : 0;
    }

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void WriteTrx(string directory, string trxName, List<(string Name, string Outcome)> outcomes, int failed)
    {
        Directory.CreateDirectory(directory);
        var total = outcomes.Count;
        var counters = new XElement("Counters", new XAttribute("total", total), new XAttribute("executed", total), new XAttribute("passed", total - failed), new XAttribute("failed", failed),
            new XAttribute("error", 0), new XAttribute("timeout", 0), new XAttribute("aborted", 0), new XAttribute("notExecuted", 0));
        var results = new XElement("Results", outcomes.Select(o => new XElement("UnitTestResult", new XAttribute("testName", o.Name), new XAttribute("outcome", o.Outcome))));
        var definitions = new XElement("TestDefinitions", new XElement("UnitTest", new XAttribute("storage", Assembly.GetEntryAssembly()!.GetName().Name + ".dll")));
        var summary = new XElement("ResultSummary", new XAttribute("outcome", failed == 0 ? "Completed" : "Failed"), counters);
        new XDocument(new XElement("TestRun", results, definitions, summary)).Save(Path.Combine(directory, trxName + ".trx"));
    }
}
