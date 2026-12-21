using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayChangedByLambdaTests
{
    private static readonly string[] Chains = ["W", "WW", "S", "SS", "WS", "WSS", "SW", "WSW", "SWS", "WSWS"];

    private static readonly string[] Thresholds = ["Always", "Third", "Never"];

    [Theory]
    [InlineData("list")]
    [InlineData("array")]
    public void ARootChangedByAStageLambdaGivesWhatSystemLinqGivesInEveryState(string root)
    {
        var result = Parity.Intercepted(Program(root));

        Assert.Null(result.Failure);
        Assert.Contains(root == "list" ? "add" : "write", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRunsShowBothTheScanThatSurvivesAChangeAndTheOneThatThrows()
    {
        var output = Run("list").Output;

        const string modified = "! System.InvalidOperationException: Collection was modified";
        Assert.Contains(modified, output, StringComparison.Ordinal);
        Assert.Contains(" = ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArrayWrittenByALambdaIsReadLiveByEveryState()
    {
        var output = Run("array").Output;

        Assert.DoesNotContain("! ", output, StringComparison.Ordinal);
        Assert.Contains(" = ", output, StringComparison.Ordinal);
    }

    private static HarnessResult Run(string root) => Parity.Intercepted(Program(root));

    private static string Program(string root)
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var chain in Chains)
        {
            foreach (var threshold in Thresholds)
            {
                text.Append(Site(root, chain, threshold));
            }
        }

        return text.Append('\n').Append(Helpers).ToString();
    }

    private static string Chain(string chain, string threshold)
    {
        var expression = new StringBuilder("a");
        var selects = 0;
        for (var stage = 0; stage < chain.Length; stage++)
        {
            if (chain[stage] == 'S')
            {
                expression.Append(".Select(x => T.S(" + stage + ", x))");
                selects++;
                continue;
            }

            var level = threshold switch
            {
                "Always" => "0",
                "Third" => (3 * (int)Math.Pow(3, selects)).ToString(System.Globalization.CultureInfo.InvariantCulture),
                _ => "1000000",
            };
            expression.Append(".Where(x => T.W(" + stage + ", x, " + level + "))");
        }

        return expression.ToString();
    }

    private static string Site(string root, string chain, string threshold)
    {
        var label = root + "." + chain + "." + threshold;
        var declaration = root == "list"
            ? "var a = new List<int> { 1, 2, 3, 4, 5 };\n        T.Reset(stage, at, a, null);\n"
            : "var a = new int[] { 1, 2, 3, 4, 5 };\n        T.Reset(stage, at, null, a);\n";
        var shown = "\"" + label + " \" + stage + at + \"";
        return "foreach (var stage in new[] { 0, 1, 2, 3 })\n{\n    foreach (var at in new[] { 1, 2, 3 })\n    {\n"
            + "        " + declaration
            + "        try { Console.WriteLine(" + shown + " = \" + T.Show("
            + Chain(chain, threshold) + ".ToArray())); }\n"
            + "        catch (Exception e)\n        {\n"
            + "            Console.WriteLine(" + shown + " ! \" + e.GetType().FullName + \": \" + e.Message);\n"
            + "        }\n    }\n}\n";
    }

    private const string Helpers = """
        static class T
        {
            private static List<int>? list;
            private static int[]? array;
            private static int stageToChange;
            private static int callToChangeAt;
            private static readonly int[] calls = new int[8];

            public static void Reset(int stage, int at, List<int>? items, int[]? numbers)
            {
                list = items;
                array = numbers;
                stageToChange = stage;
                callToChangeAt = at;
                Array.Clear(calls);
            }

            public static string Show(int[] value) => "[" + string.Join(",", value) + "]";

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

                if (list is not null)
                {
                    list.Add(100);
                    Console.WriteLine("add");
                }
                else
                {
                    array![array.Length - 1] = 100;
                    Console.WriteLine("write");
                }
            }
        }
        """;
}
