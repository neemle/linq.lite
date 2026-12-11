using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToListCallSiteTests
{
    private static readonly string[] Chains =
    [
        "a.Select(x => x + 1).ToList()",
        "a.Where(x => x % 2 == 1).ToList()",
        "a.Where(x => x % 2 == 1).Select(x => x * 2).ToList()",
    ];

    public static TheoryData<bool, int, int> Cases
    {
        get
        {
            var data = new TheoryData<bool, int, int>();
            foreach (var overList in new[] { false, true })
            {
                for (var chain = 0; chain < Chains.Length; chain++)
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        data.Add(overList, chain, length);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void RepeatedCallsOfOneCallSiteReturnIndependentListsThatKeepTheirContents(bool overList, int chain, int length)
    {
        var source = Program(overList, Chains[chain], length);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source);

        var expected = string.Concat("distinct True", Environment.NewLine, "unchanged True", Environment.NewLine, "isolated True", Environment.NewLine);
        Assert.Equal(expected, classic.Output);
        Assert.Equal(expected, generated.Output);
    }

    private static string Program(bool overList, string chain, int length)
    {
        var values = string.Join(", ", Enumerable.Range(1, length));
        var declaration = overList ? "List<int> a = new() { " + values + " };" : "int[] a = { " + values + " };";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + declaration + "\n"
            + "var results = new List<List<int>>();\n"
            + "var snapshots = new List<string>();\n"
            + "for (var i = 0; i < 4; i++)\n{\n"
            + "    var r = " + chain + ";\n"
            + "    results.Add(r);\n"
            + "    snapshots.Add(string.Join(\",\", r));\n"
            + "}\n"
            + "Console.WriteLine(\"distinct \" + (results.Distinct(ReferenceEqualityComparer.Instance).Count() == results.Count));\n"
            + "Console.WriteLine(\"unchanged \" + results.Select((r, i) => string.Join(\",\", r) == snapshots[i] && snapshots[i] == snapshots[0]).All(same => same));\n"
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
            + "Console.WriteLine(\"isolated \" + isolated);\n";
    }
}
