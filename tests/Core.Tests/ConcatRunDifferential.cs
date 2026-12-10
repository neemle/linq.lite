using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatRunDifferential
{
    private static readonly string[] Terminals = ["ToArray", "Count", "Last"];

    internal static void LongRunEqualsLinq()
    {
        foreach (var operands in new[] { 31, 100, ConcatLimit.Most - 1 })
            foreach (var terminal in Terminals)
            {
                var program = Compiled(operands, terminal);
                var data = Enumerable.Range(0, operands)
                    .Select(i => i % 3 == 0 ? Array.Empty<int>() : new[] { i, -i }).ToArray();
                var chain = data.Skip(1).Aggregate((IEnumerable<int>)data[0], (left, right) => left.Concat(right));
                var expected = RulesDifferential.Answer(() => Describe(Terminal(chain, terminal)), []);
                var run = new Interpreter(program, [.. data], (_, _) => null);
                var actual = RulesDifferential.Answer(() => Describe(run.Run()), []);
                var site = $"{operands} operands, {terminal}";
                Harness.Require(expected == actual, $"{site}: linq {expected} / program {actual}");
            }
    }

    private static Program Compiled(int operands, string terminal)
    {
        var element = new ElementType("int");
        var builder = PlanBuilder.From(new ArraySource(element));
        for (var i = 1; i < operands; i++) builder.Concat(new ArraySource(element));
        var plan = terminal switch { "ToArray" => builder.ToArray(), "Count" => builder.Count(), _ => builder.Last() };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, $"a run of {operands} operands was not compiled");
        var program = ((Compiled)outcome).Program;
        StageOrderTests.RequireWithinFive(program);
        return program;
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
