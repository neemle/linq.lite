using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToListIdentityTests
{
    private static readonly string[] Chains =
    [
        "a.Select(x => x + 1).ToList()",
        "a.Select(x => x + 1).Select(x => x * 2).ToList()",
        "a.Where(x => x > 1).ToList()",
        "a.Where(x => x > 0).Select(x => x * 2).ToList()",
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
    public void ToListReturnsANewListThatSharesNothingWithTheSource(bool overList, int chain, int length)
    {
        var source = Program(overList, Chains[chain], length);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source);

        var expected = string.Concat("same False", Environment.NewLine, "sourceKept True", Environment.NewLine, "resultKept True", Environment.NewLine);
        Assert.Equal(expected, classic.Output);
        Assert.Equal(expected, generated.Output);
    }

    private static string Program(bool overList, string chain, int length)
    {
        var values = string.Join(", ", Enumerable.Range(1, length));
        var declaration = overList ? "List<int> a = new() { " + values + " };" : "int[] a = { " + values + " };";
        var mutateSource = overList ? "a.Add(7); if (a.Count > 0) a[0] = -5;" : "if (a.Length > 0) a[0] = -5;";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + declaration + "\n"
            + "var r = " + chain + ";\n"
            + "Console.WriteLine(\"same \" + ReferenceEquals(r, a));\n"
            + "var sourceBefore = string.Join(\",\", a);\n"
            + "r.Add(99); if (r.Count > 0) r[0] = -1;\n"
            + "Console.WriteLine(\"sourceKept \" + (string.Join(\",\", a) == sourceBefore));\n"
            + "var r2 = " + chain + ";\n"
            + "var resultBefore = string.Join(\",\", r2);\n"
            + mutateSource + "\n"
            + "Console.WriteLine(\"resultKept \" + (string.Join(\",\", r2) == resultBefore));\n";
    }
}
