namespace LinqLite.Integration.Tests;

internal static class AllocationLoop
{
    public const int Passes = 4;

    public const int CallsPerPass = 2000;

    public const int SettleCalls = 200;

    public const string ControlTypes =
        "interface IDiagBox<T>\n{\n    bool All(Func<T, bool> predicate);\n}\n"
        + "sealed class DiagBox<T> : IDiagBox<T>, IEnumerable<T>\n{\n"
        + "    public bool All(Func<T, bool> predicate) => true;\n"
        + "    public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();\n"
        + "    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();\n}\n"
        + "static class DiagControl\n{\n"
        + "    public static bool Run<T>(IEnumerable<T> source, Func<T, bool> predicate) =>\n"
        + "        ((IDiagBox<T>)source).All(predicate);\n}\n";

    public static string Text(string call, bool diagnose = false, string? control = null) =>
        "var events = new List<string>();\nvar tag = \"m1\";\n"
        + (control is null ? string.Empty : "var box = new DiagBox<" + control + ">();\n")
        + Measure(call, control) + (diagnose ? Diagnostic : Verdict);

    private static string Measure(string call, string? control) =>
        "long[] Measure()\n{\n"
        + Drain
        + "    for (var warm = 0; warm < 500; warm++) " + call + "\n"
        + "    long worst = 0;\n    long total = 0;\n    long first = -1;\n    var clean = 0;\n"
        + "    for (var attempt = 0; attempt < 400 && clean < " + Passes + "; attempt++)\n    {\n"
        + Settle(call)
        + Pass(call, control)
        + "        if (GC.CollectionCount(0) != collections) continue;\n"
        + "        clean++;\n"
        + "        if (passTotal > total) { total = passTotal; first = passFirst; }\n"
        + "        if (passWorst > worst) worst = passWorst;\n"
        + "    }\n"
        + "    return new[] { worst, total, clean, first };\n}\n";

    private const string Drain =
        "    GC.Collect();\n    GC.WaitForPendingFinalizers();\n"
        + "    GC.Collect();\n    GC.WaitForPendingFinalizers();\n"
        + "    System.Threading.Thread.Sleep(50);\n";

    private static string Settle(string call) =>
        "        GC.Collect(0);\n"
        + "        for (var settle = 0; settle < " + SettleCalls + "; settle++) " + call + "\n";

    private static string ControlStep(string? control) => control is null
        ? string.Empty
        : "            var controlBefore = GC.GetAllocatedBytesForCurrentThread();\n"
        + "            DiagControl.Run<" + control + ">(box, p);\n"
        + "            var controlBytes = GC.GetAllocatedBytesForCurrentThread() - controlBefore;\n"
        + "            if (controlBytes > 0 && events.Count < 12)\n"
        + "                Note(events, tag + \"-control\", step, controlBytes);\n";

    private static string Pass(string call, string? control) =>
        "        var collections = GC.CollectionCount(0);\n"
        + "        long passWorst = 0;\n        long passTotal = 0;\n        long passFirst = -1;\n"
        + "        for (var step = 0; step < " + CallsPerPass + "; step++)\n        {\n"
        + "            var before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "            " + call + "\n"
        + "            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "            passTotal += bytes;\n"
        + "            if (bytes > passWorst) passWorst = bytes;\n"
        + "            if (bytes > 0 && passFirst < 0) passFirst = step;\n"
        + "            if (bytes > 0 && events.Count < 12) Note(events, tag, step, bytes);\n"
        + ControlStep(control)
        + "        }\n";

    private const string Verdict =
        "var seen = Measure();\n"
        + "for (var again = 0; again < 2 && seen[1] > 0; again++)\n{\n"
        + "    var next = Measure();\n"
        + "    var stop = next[1] == 0 || next[0] == seen[0];\n"
        + "    seen = next;\n"
        + "    if (stop) break;\n"
        + "}\n"
        + "Console.WriteLine(seen[0] + \" \" + seen[1] + \" \" + seen[2] + \" \" + seen[3]);\n"
        + "foreach (var line in events) Console.WriteLine(line);\n"
        + "static void Note(List<string> events, string tag, int step, long bytes) =>\n"
        + "    events.Add(\"alloc \" + tag + \" \" + DateTime.UtcNow.Ticks + \" \" + step + \" \" + bytes);\n\n";

    private const string Diagnostic =
        "var last = new long[4];\n"
        + "foreach (var round in new[] { \"m1\", \"m2\", \"m3\", \"m4\" })\n{\n"
        + "    tag = round;\n"
        + "    last = Measure();\n"
        + "    events.Add(\"round \" + round + \" \" + DateTime.UtcNow.Ticks + \" \" + string.Join(\" \", last));\n"
        + "    System.Threading.Thread.Sleep(400);\n"
        + "}\n"
        + "Console.WriteLine(last[0] + \" \" + last[1] + \" \" + last[2] + \" \" + last[3]);\n"
        + "foreach (var line in events) Console.WriteLine(line);\n"
        + "static void Note(List<string> events, string tag, int step, long bytes) =>\n"
        + "    events.Add(\"alloc \" + tag + \" \" + DateTime.UtcNow.Ticks + \" \" + step + \" \" + bytes);\n\n";
}
