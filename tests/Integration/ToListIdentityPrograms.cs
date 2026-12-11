namespace LinqLite.Integration.Tests;

internal static class ToListIdentityPrograms
{
    public static string Source(bool overList, int length, string setup, string chain, string trailer)
    {
        var values = string.Join(", ", Enumerable.Range(1, length));
        var declaration = overList ? "List<int> a = new() { " + values + " };" : "int[] a = { " + values + " };";
        var mutateSource = overList ? "a.Add(7); if (a.Count > 0) a[0] = -5;" : "if (a.Length > 0) a[0] = -5;";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + declaration + "\n"
            + setup
            + "var r = " + chain + ";\n"
            + "Console.WriteLine(\"same \" + ReferenceEquals(r, a));\n"
            + "var sourceBefore = string.Join(\",\", a);\n"
            + "r.Add(99); if (r.Count > 0) r[0] = -1;\n"
            + "Console.WriteLine(\"sourceKept \" + (string.Join(\",\", a) == sourceBefore));\n"
            + "var r2 = " + chain + ";\n"
            + "var resultBefore = string.Join(\",\", r2);\n"
            + mutateSource + "\n"
            + "Console.WriteLine(\"resultKept \" + (string.Join(\",\", r2) == resultBefore));\n"
            + trailer;
    }
}
