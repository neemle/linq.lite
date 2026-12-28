using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericToListTests
{
    private const string Setup = "Func<int, bool> p = x => x % 2 == 1;\nFunc<int, int> g = x => x + 1;\n";

    private static readonly string[] Chains =
    [
        "G.Select(a, g)",
        "G.Where(a, p)",
        "G.Both(a, p, g)",
        "G.Twice(a, g)",
        "G.WhereTwice(a, p, g)",
    ];

    private static readonly string Identity = Lines("same False", "sourceKept True", "resultKept True");

    private static readonly string CallSite = Lines("distinct True", "unchanged True", "isolated True");

    public static TheoryData<int, bool, int> Cases
    {
        get
        {
            var data = new TheoryData<int, bool, int>();
            for (var chain = 0; chain < Chains.Length; chain++)
            {
                foreach (var overList in new[] { false, true })
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        data.Add(chain, overList, length);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ToListAtAGenericSiteReturnsANewListThatSharesNothingWithTheSource(int chain, bool overList, int length)
    {
        var source = ToListIdentityPrograms.Source(overList, length, Setup, Chains[chain], Methods(overList));

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source);

        Assert.Equal(Identity, classic.Output);
        Assert.Equal(Identity, generated.Output);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void RepeatedCallsOfOneGenericSiteReturnIndependentListsThatKeepTheirContents(
        int chain,
        bool overList,
        int length)
    {
        var source = ToListCallSitePrograms.Source(overList, length, Setup, Chains[chain], Methods(overList));

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source, left: ToListCallSitePrograms.Left);

        Assert.Equal(CallSite, classic.Output);
        Assert.Equal(CallSite, generated.Output);
    }

    private static string Methods(bool overList)
    {
        var root = overList ? "List<E>" : "E[]";
        return "static class G\n{\n"
            + "    public static List<E> Select<E>(" + root + " a, Func<E, E> g) => a.Select(g).ToList();\n"
            + "    public static List<E> Where<E>(" + root + " a, Func<E, bool> p) => a.Where(p).ToList();\n"
            + "    public static List<E> Both<E>(" + root + " a, Func<E, bool> p, Func<E, E> g)\n"
            + "        => a.Where(p).Select(g).ToList();\n"
            + "    public static List<E> Twice<E>(" + root + " a, Func<E, E> g) => a.Select(g).Select(g).ToList();\n"
            + "    public static List<E> WhereTwice<E>(" + root + " a, Func<E, bool> p, Func<E, E> g)\n"
            + "        => a.Where(p).Select(g).Select(g).ToList();\n"
            + "}\n";
    }

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));
}
