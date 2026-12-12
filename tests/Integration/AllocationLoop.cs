namespace LinqLite.Integration.Tests;

internal static class AllocationLoop
{
    public const int Passes = 4;

    public const int CallsPerPass = 2000;

    public const int SettleCalls = 200;

    public static string Text(string call, bool diagnose = false) =>
        "var events = new List<string>();\nvar tag = \"m1\";\n"
        + Measure(call) + (diagnose ? Diagnostic : Verdict);

    private static string Measure(string call) =>
        "long[] Measure()\n{\n"
        + "    for (var warm = 0; warm < 500; warm++) " + call + "\n"
        + "    long worst = 0;\n    long total = 0;\n    long first = -1;\n    var clean = 0;\n"
        + "    for (var attempt = 0; attempt < 400 && clean < " + Passes + "; attempt++)\n    {\n"
        + Settle(call)
        + Pass(call)
        + "        if (GC.CollectionCount(0) != collections) continue;\n"
        + "        clean++;\n"
        + "        if (passTotal > total) { total = passTotal; first = passFirst; }\n"
        + "        if (passWorst > worst) worst = passWorst;\n"
        + "    }\n"
        + "    return new[] { worst, total, clean, first };\n}\n";

    private static string Settle(string call) =>
        "        GC.Collect(0);\n"
        + "        for (var settle = 0; settle < " + SettleCalls + "; settle++) " + call + "\n";

    private static string Pass(string call) =>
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
