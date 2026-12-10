using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatRunDifferential
{
    private static readonly string[] Terminals = ["ToArray", "Count", "Last"];

    internal static void LongRunEqualsLinq()
    {
        foreach (var operands in new[] { 31, 45, ChainWarning.PlainFrom, 2 * ChainWarning.PlainFrom })
            foreach (var terminal in Terminals)
                foreach (var nulls in new[] { Array.Empty<int>(), [0], [7, 20] })
                {
                    var (program, packed) = Compiled(operands, terminal);
                    var taken = program.Parameters.Length;
                    Harness.Require(taken <= PackedRun.ParameterLimit, $"a program of {taken} parameters");
                    var data = Enumerable.Range(0, operands)
                        .Select(i => nulls.Contains(i) ? null! : i % 3 == 0 ? Array.Empty<int>() : new[] { i, -i })
                        .ToArray();
                    var expected = RulesDifferential.Answer(() => Describe(Terminal(Chain(data), terminal)), []);
                    object?[] arguments = packed ? [data] : [.. data];
                    var run = new Interpreter(program, arguments, (_, _) => null);
                    var actual = RulesDifferential.Answer(() => Describe(run.Run()), []);
                    var site = $"{operands} operands, {terminal}, nulls {string.Join("/", nulls)}";
                    Harness.Require(expected == actual, $"{site}: linq {expected} / program {actual}");
                }
    }

    private static IEnumerable<int> Chain(int[][] data) =>
        data.Skip(1).Aggregate((IEnumerable<int>)data[0], (left, right) => left.Concat(right));

    private static (Program Program, bool Packed) Compiled(int operands, string terminal)
    {
        var element = new ElementType("int");
        var builder = PlanBuilder.From(new ArraySource(element));
        for (var i = 1; i < operands; i++) builder.Concat(new ArraySource(element));
        var plan = terminal switch { "ToArray" => builder.ToArray(), "Count" => builder.Count(), _ => builder.Last() };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, $"a run of {operands} operands was not compiled");
        return (((Compiled)outcome).Program, PackedRun.Applies(plan));
    }

    private static object Terminal(IEnumerable<int> chain, string terminal) => terminal switch
    {
        "ToArray" => chain.ToArray(),
        "Count" => chain.Count(),
        _ => chain.Last(),
    };

    private static object? Describe(object? result) =>
        result is int[] array ? string.Join(",", array) : result;
}
