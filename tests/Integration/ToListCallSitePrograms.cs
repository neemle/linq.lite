namespace LinqLite.Integration.Tests;

internal static class ToListCallSitePrograms
{
    // The program asks its own results two questions, of a list of lists under a comparer of references and of a
    // sequence of answers: neither is the chain under test and both stay on System.Linq.
    public static readonly string[] Left = ["All RootTypeNotSupported", "Distinct.Count LinkOutsideUnitTable"];

    public static string Source(bool overList, int length, string setup, string chain, string trailer)
    {
        var values = string.Join(", ", Enumerable.Range(1, length));
        var declaration = overList ? "List<int> a = new() { " + values + " };" : "int[] a = { " + values + " };";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + declaration + "\n"
            + setup
            + "var results = new List<List<int>>();\n"
            + "var snapshots = new List<string>();\n"
            + "for (var i = 0; i < 4; i++)\n{\n"
            + "    var r = " + chain + ";\n"
            + "    results.Add(r);\n"
            + "    snapshots.Add(string.Join(\",\", r));\n"
            + "}\n"
            + "var unique = results.Distinct(ReferenceEqualityComparer.Instance).Count();\n"
            + "Console.WriteLine(\"distinct \" + (unique == results.Count));\n"
            + "var same = results.Select(\n"
            + "    (r, i) => string.Join(\",\", r) == snapshots[i] && snapshots[i] == snapshots[0]);\n"
            + "Console.WriteLine(\"unchanged \" + same.All(item => item));\n"
            + "var isolated = true;\n"
            + "for (var i = 0; i < results.Count; i++)\n{\n"
            + "    results[i].Add(99);\n"
            + "    if (results[i].Count > 1) results[i][0] = -1 - i;\n"
            + "    for (var j = 0; j < results.Count; j++)\n    {\n"
            + "        if (j != i && string.Join(\",\", results[j]) != snapshots[j]) isolated = false;\n"
            + "    }\n"
            + "    results[i].Clear();\n"
            + "    results[i].AddRange(snapshots[i].Length == 0 ? [] : snapshots[i].Split(',').Select(int.Parse));\n"
            + "}\n"
            + "Console.WriteLine(\"isolated \" + isolated);\n"
            + trailer;
    }
}
