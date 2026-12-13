using System.Globalization;
using System.Text;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleTraceMechanicsTests
{
    private const int MaxLength = 4;

    private const string Driver = """

        internal static class Mechanics
        {
            private static readonly Dictionary<string, Func<string>> Ops = new()
            {
        __OPS__
            };

            private static string Act(Action action)
            {
                action();
                return string.Empty;
            }

            private static string Try<T>(Func<T> call)
            {
                try
                {
                    var value = call();
                    return value switch
                    {
                        bool flag => flag ? "T" : "F",
                        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
                    };
                }
                catch (InvalidOperationException)
                {
                    return "!";
                }
            }

            public static string Play(string script)
            {
                var tokens = new List<string>();
                foreach (var name in script.Split(' '))
                {
                    tokens.Add(Ops[name]());
                }

                return Trace.Record(script, string.Join("|", tokens));
            }

            private static string Line(string id, string copy, bool same, string original) =>
                id + "\t" + copy + "\t" + same + "\t" + original;

            public static string ArrayRow(int length)
            {
                var original = Enumerable.Range(1, length).ToArray();
                var copy = Trace.Copy(original)!;
                Trace.Flip(original);
                return Line("array." + length, Trace.Show(copy), ReferenceEquals(copy, original), Trace.Show(original));
            }

            public static string ListRow(int length)
            {
                var original = Enumerable.Range(1, length).ToList();
                var copy = Trace.Copy(original)!;
                Trace.Flip(original);
                return Line("list." + length, Trace.Show(copy), ReferenceEquals(copy, original), Trace.Show(original));
            }

            public static string Nulls()
            {
                Trace.Flip((int[]?)null);
                Trace.Flip((List<int>?)null);
                return "nulls\t" + (Trace.Copy((int[]?)null) is null) + "\t" + (Trace.Copy((List<int>?)null) is null);
            }
        }

        internal static class Program
        {
            private static int Main()
            {
                foreach (var script in Scripts.Split('\n'))
                {
                    Console.WriteLine(Mechanics.Play(script));
                }

                for (var length = 0; length <= __MAX__; length++)
                {
                    Console.WriteLine(Mechanics.ArrayRow(length));
                    Console.WriteLine(Mechanics.ListRow(length));
                }

                Console.WriteLine(Mechanics.Nulls());
                return 0;
            }

            private const string Scripts = "__SCRIPTS__";
        }
        """;

    private static readonly IReadOnlyList<string> Scripts = BuildScripts();

    private static readonly Lazy<string[]> Output = new(Run);

    private static IReadOnlyList<string> BuildScripts()
    {
        var probes = TraceOps.Probes.Select(probe => new[] { probe })
            .Concat(TraceOps.Probes.SelectMany(first => TraceOps.Probes.Select(second => new[] { first, second })))
            .Prepend([]);
        return
        [
            .. from prefix in TraceOps.Prefixes
               from setup in TraceOps.Setups
               from disarm in new[] { string.Empty, " disarm" }
               from calls in probes
               select prefix + setup + disarm + string.Concat(calls.Select(call => " " + call)),
        ];
    }

    private static string[] Run()
    {
        var ops = string.Join(
            "\n",
            TraceOps.All.Select(op => "            [\"" + op.Key + "\"] = () => " + op.Value.Code + ","));
        var program = Driver
            .Replace("__OPS__", ops, StringComparison.Ordinal)
            .Replace("__MAX__", MaxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("__SCRIPTS__", string.Join("\\n", Scripts), StringComparison.Ordinal);
        var usings = "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Globalization;\n"
            + "using System.Linq;\n\nnamespace Oracle;\n\n";
        var result = Harness.Run(
            usings + Support.Source + program,
            new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" });
        Assert.Null(result.Failure);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    }

    private static string Expected(TraceModel model, string script)
    {
        var tokens = script.Split(' ').Select(name => TraceOps.All[name].Model(model));
        return script + "\t" + string.Join("|", tokens) + "\t" + model.Log;
    }

    [Fact]
    public void EveryScriptOfResetDisarmAndTheAnswerFunctionsGivesTheOutcomeAndCallLogOfTheModel()
    {
        var model = new TraceModel();
        var expected = Scripts.Select(script => Expected(model, script)).ToList();
        var actual = Output.Value.Take(Scripts.Count).ToList();

        Assert.Equal(expected.Count, actual.Count);
        Assert.Empty(expected.Zip(actual).Where(pair => pair.First != pair.Second).Take(3));
    }

    [Fact]
    public void CopyTakesAnIndependentCopyAndFlipReversesInPlaceForEveryLengthOfArrayAndList()
    {
        var rows = Output.Value.Skip(Scripts.Count).ToList();
        var expected = new List<string>();
        for (var length = 0; length <= MaxLength; length++)
        {
            var forward = "[" + string.Join(",", Enumerable.Range(1, length)) + "]";
            var backward = "[" + string.Join(",", Enumerable.Range(1, length).OrderDescending()) + "]";
            expected.Add("array." + length + "\t" + forward + "\tFalse\t" + backward);
            expected.Add("list." + length + "\t" + forward + "\tFalse\t" + backward);
        }

        expected.Add("nulls\tTrue\tTrue");
        Assert.Equal(expected, rows);
    }
}
