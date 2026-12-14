using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EarlyExitReleaseTests
{
    private static readonly (string Layout, string Chain)[] Layouts =
    [
        ("where-only", "a.Where(p)"),
        ("carrier", "a.Select(g)"),
        ("prefix-and-carrier", "a.Where(p).Select(g)"),
        ("select-tail", "a.Select(g).Select(g)"),
        ("where-tail", "a.Select(g).Where(p)"),
        ("prefix-and-tails", "a.Where(p).Select(g).Select(g).Where(p)"),
    ];

    private static readonly string[] Roots = ["int[]", "List<int>"];

    private static readonly string[] Terminals = ["Any", "First", "FirstOrDefault", "Last", "LastOrDefault"];

    private static readonly string[] Bad =
    [
        "null",
        "throw-first",
        "throw-third",
    ];

    public static TheoryData<string, string, string, string> Rows
    {
        get
        {
            var data = new TheoryData<string, string, string, string>();
            foreach (var root in Roots)
            {
                foreach (var (layout, chain) in Layouts)
                {
                    foreach (var terminal in Terminals)
                    {
                        foreach (var bad in Bad)
                        {
                            data.Add(root, layout + ":" + chain, terminal, bad);
                        }
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void ABadLambdaAtAGenericSiteGivesSystemLinqsAnswerAndTheNextCallsAnswerIsRight(
        string root,
        string layout,
        string terminal,
        string bad)
    {
        var result = Parity.Intercepted(Program(root, Chain(layout), terminal, bad));

        Assert.Null(result.Failure);
        Assert.Contains("again", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void AfterABadLambdaAtAGenericSiteEveryCarrierIsBackAndTheNextCallsAllocateNothing(
        string root,
        string layout,
        string terminal,
        string bad)
    {
        var on = ThrowCosts.Of(Harness.Run(Allocation(root, Chain(layout), terminal, bad)));

        Assert.Equal(0, on.AfterThrow);
        Assert.Equal(0, on.WorstAfterThrow);
        Assert.Equal(0, on.Second);
        Assert.Equal(0, on.WorstSecond);
    }

    private static string Chain(string layout) => layout[(layout.IndexOf(':', StringComparison.Ordinal) + 1)..];

    private static string Target(string chain) => chain.Contains("Where", StringComparison.Ordinal) ? "p" : "g";

    private static string Lambda(string chain, string bad)
    {
        var predicate = Target(chain) == "p";
        var type = predicate ? "Func<int, bool>" : "Func<int, int>";
        var rest = predicate ? "x > 1" : "x";
        return bad switch
        {
            "null" => "(" + type + ")null!",
            "throw-first" => "x => ++S.N == 1 ? throw new InvalidOperationException() : " + rest,
            _ => "x => ++S.N == 3 ? throw new InvalidOperationException() : " + rest,
        };
    }

    private static string Arguments(string chain, string bad) =>
        Target(chain) == "p" ? Lambda(chain, bad) + ", D.Gf" : "D.P, " + Lambda(chain, bad);

    private static string Passed(string chain, string bad) =>
        Target(chain) == "p" ? Lambda(chain, bad) + ", g" : "p, " + Lambda(chain, bad);

    private static string Result(string terminal) => terminal switch
    {
        "Any" => "bool",
        "First" or "Last" => "T",
        _ => "T?",
    };

    private static string Generic(string root, string chain, string terminal) =>
        "static class G\n{\n    public static " + Result(terminal) + " Run<T>("
        + (root == "int[]" ? "T[]" : "List<T>") + " a, Func<T, bool> p, Func<T, T> g)\n"
        + "        => " + chain + "." + terminal + "();\n}\n\n"
        + "static class S\n{\n    public static int N;\n}\n";

    private static string Program(string root, string chain, string terminal, string bad) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 6) + ";\n"
        + "Func<int, bool> p = x => x > 1;\nFunc<int, int> g = x => x;\n"
        + "for (var round = 0; round < 3; round++)\n{\n    S.N = 0;\n"
        + "    try { Console.WriteLine(G.Run(a, " + Passed(chain, bad) + ")); }\n"
        + "    catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.ParamName); }\n"
        + "    catch (InvalidOperationException) { Console.WriteLine(\"IOE\"); }\n"
        + "    Console.WriteLine(\"again \" + G.Run(a, p, g));\n}\n\n"
        + Generic(root, chain, terminal);

    private static string Allocation(string root, string chain, string terminal, string bad)
    {
        var next = "G.Run(a, D.P, D.Gf)";
        var asInt = terminal == "Any" ? "(" + next + ") ? 1 : 0" : next;
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + root + " a = " + TerminalPredicatePrograms.Value(root, 8) + ";\n"
            + "for (var i = 0; i < 500; i++) Next(a);\n"
            + "for (var i = 0; i < 200; i++) Cycle(a);\n"
            + "for (var i = 0; i < 500; i++) Next(a);\n"
            + "long cycles = 0, afterThrow = 0, second = 0, worstAfter = 0, worstSecond = 0;\n"
            + "const int rounds = 1000;\n"
            + "for (var i = 0; i < rounds; i++)\n{\n"
            + "    var start = GC.GetAllocatedBytesForCurrentThread();\n    Cycle(a);\n"
            + "    var mid = GC.GetAllocatedBytesForCurrentThread();\n    Next(a);\n"
            + "    var next = GC.GetAllocatedBytesForCurrentThread();\n    Next(a);\n"
            + "    var end = GC.GetAllocatedBytesForCurrentThread();\n"
            + "    cycles += mid - start;\n    afterThrow += next - mid;\n    second += end - next;\n"
            + "    worstAfter = Math.Max(worstAfter, next - mid);\n"
            + "    worstSecond = Math.Max(worstSecond, end - next);\n}\n\n"
            + "long[] line = [cycles / rounds, afterThrow / rounds, second / rounds, worstAfter, worstSecond];\n"
            + "Console.WriteLine(string.Join(\" \", line));\n\n"
            + "static int Next(" + root + " a) => " + asInt + ";\n\n"
            + "static void Cycle(" + root + " a)\n{\n    S.N = 0;\n    try\n    {\n"
            + "        G.Run(a, " + Arguments(chain, bad) + ");\n"
            + "    }\n    catch (Exception)\n    {\n    }\n}\n\n"
            + "static class D\n{\n"
            + "    public static readonly Func<int, bool> P = x => x > 1;\n"
            + "    public static readonly Func<int, int> Gf = x => x;\n}\n\n"
            + Generic(root, chain, terminal);
    }
}
