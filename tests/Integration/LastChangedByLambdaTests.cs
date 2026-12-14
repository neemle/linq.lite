using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LastChangedByLambdaTests
{
    private static readonly string[] Chains = ["W", "WW", "S", "SS", "WS", "WSS", "SW", "WSW", "SWS", "WSWS"];

    private static readonly string[] Thresholds = ["Always", "Third", "Never"];

    private static readonly string[] Terminals = ["Last", "LastOrDefault"];

    public static TheoryData<string> TerminalNames()
    {
        var data = new TheoryData<string>();
        foreach (var terminal in Terminals)
        {
            data.Add(terminal);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(TerminalNames))]
    public void ListChangedByAStageLambdaGivesWhatSystemLinqGivesInEveryListState(string terminal)
    {
        var result = Run(terminal);

        Assert.Null(result.Failure);
        Assert.Contains("add", result.Output, StringComparison.Ordinal);
        Assert.Contains("remove", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRunsShowBothTheScanThatSurvivesAChangeAndTheOneThatThrows()
    {
        var output = string.Concat(Terminals.Select(terminal => Run(terminal).Output));

        var modified = "! System.InvalidOperationException: Collection was modified";
        Assert.Contains(modified, output, StringComparison.Ordinal);
        Assert.Contains(" = ", output, StringComparison.Ordinal);
    }

    private static HarnessResult Run(string terminal) => Parity.Intercepted(Program(terminal));

    private static string Program(string terminal)
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var chain in Chains)
        {
            foreach (var threshold in Thresholds)
            {
                text.Append(Site(chain, threshold, terminal));
            }
        }

        return text.Append('\n').Append(Helpers).ToString();
    }

    private static string Chain(string chain, string threshold)
    {
        var expression = "a";
        var selects = 0;
        for (var stage = 0; stage < chain.Length; stage++)
        {
            if (chain[stage] == 'S')
            {
                expression += ".Select(x => T.S(" + stage + ", x))";
                selects++;
                continue;
            }

            var level = threshold switch
            {
                "Always" => "0",
                "Third" => Third(selects),
                _ => "1000000",
            };
            expression += ".Where(x => T.W(" + stage + ", x, " + level + "))";
        }

        return expression;
    }

    private static string Site(string chain, string threshold, string terminal)
    {
        var expression = Chain(chain, threshold);
        var label = chain + "." + threshold + "." + terminal;
        var loop = "foreach (var mode in new[] { 0, 1 })\n{\nforeach (var stage in new[] { 0, 1, 2, 3 })\n{\n"
            + "    foreach (var at in new[] { 1, 2, 3, 4, 5 })\n    {\n"
            + "        var a = new List<int> { 1, 2, 3, 4, 5 };\n        T.Reset(mode, stage, at, a);\n";
        var shown = "\"" + label + " \" + mode + stage + at + \"";
        return loop
            + "        try { Console.WriteLine(" + shown + " = \" + T.Show(" + expression + "." + terminal + "())); }\n"
            + "        catch (Exception e)\n        {\n"
            + "            Console.WriteLine(" + shown + " ! \" + e.GetType().FullName + \": \" + e.Message);\n"
            + "        }\n"
            + "    }\n}\n}\n";
    }

    private static string Third(int selects) =>
        (3 * (int)Math.Pow(3, selects)).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private const string Helpers = """
        static class T
        {
            private static List<int> list = new();
            private static int modeToUse;
            private static int stageToChange;
            private static int callToChangeAt;
            private static readonly int[] calls = new int[8];

            public static void Reset(int mode, int stage, int at, List<int> items)
            {
                list = items;
                modeToUse = mode;
                stageToChange = stage;
                callToChangeAt = at;
                Array.Clear(calls);
            }

            public static string Show(object? value) => value is null ? "null" : value.ToString()!;

            public static bool W(int stage, int x, int level)
            {
                Console.WriteLine("w" + stage + ":" + x);
                Tick(stage);
                return x >= level;
            }

            public static int S(int stage, int x)
            {
                Console.WriteLine("s" + stage + ":" + x);
                Tick(stage);
                return x * 3;
            }

            private static void Tick(int stage)
            {
                calls[stage]++;
                if (stage != stageToChange || calls[stage] != callToChangeAt)
                {
                    return;
                }

                if (modeToUse == 0)
                {
                    list.Add(100);
                    Console.WriteLine("add");
                }
                else if (list.Count > 0)
                {
                    list.RemoveAt(0);
                    Console.WriteLine("remove");
                }
            }
        }
        """;
}
