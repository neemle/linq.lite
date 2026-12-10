using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatLeadDifferential
{
    private static readonly string[] Shapes = ["W", "S", "WS", "SW"];

    private static readonly StaticSource[] Kinds = [StaticSource.Array, StaticSource.List];

    private static readonly string[] Names =
    [
        "Count", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt-1", "ElementAt0", "ElementAt2",
        "ElementAt9", "ElementAtOrDefault2", "ElementAtOrDefault9", "Contains3", "Contains99",
    ];

    private static readonly int[][] Items = [[], [3], [1, 2, 3, 4, 5, 6]];

    internal static void EqualsLinq()
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var lead in Kinds)
                foreach (var second in Kinds)
                    foreach (var name in Names)
                    {
                        var program = Compiled(shape, lead, second, name, found);
                        if (program == null) continue;
                        foreach (var first in Items)
                            foreach (var other in Items)
                                Compare(program, (shape, lead, second, name), (first, other), found);
                    }
        Harness.Require(found.Count == 0, found.Count + " differences: " + string.Join(Environment.NewLine, found.Take(12)));
    }

    private static Program? Compiled(string shape, StaticSource lead, StaticSource second, string name, List<string> found)
    {
        var builder = PlanBuilder.From(new PlanSpec(lead, "", 0, "Count", 0).PlanSource);
        foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(new ElementType("int"));
        builder.Concat(new PlanSpec(second, "", 0, "Count", 0).PlanSource);
        var plan = name switch
        {
            "Count" => builder.Count(),
            "Any" => builder.Any(),
            "First" => builder.First(),
            "FirstOrDefault" => builder.First(true),
            "Last" => builder.Last(),
            "LastOrDefault" => builder.Last(true),
            _ when name.StartsWith("Contains", StringComparison.Ordinal) => builder.Contains(),
            _ => builder.ElementAt(name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal)),
        };
        if (SiteCompiler.Compile(plan) is Compiled outcome) return outcome.Program;
        found.Add($"declined {shape} {lead} {second} {name}");
        return null;
    }

    private static int? Argument(string name) => name switch
    {
        "ElementAt-1" => -1,
        "ElementAt0" => 0,
        "ElementAt2" or "ElementAtOrDefault2" => 2,
        "ElementAt9" or "ElementAtOrDefault9" => 9,
        "Contains3" => 3,
        "Contains99" => 99,
        _ => null,
    };

    private static IEnumerable<int> Lead(string shape, StaticSource kind, int[] data, List<string> trace)
    {
        IEnumerable<int> chain = RulesDifferential.Make(kind == StaticSource.Array ? Runtime.Array : Runtime.List, data, trace);
        var variant = 0;
        foreach (var c in shape)
        {
            var v = variant++;
            chain = c == 'W'
                ? chain.Where(x => RulesDifferential.Traced(trace, $"w{v}({x})", Lambdas.Predicate(v)(x)))
                : chain.Select(x => RulesDifferential.Traced(trace, $"s{v}({x})", Lambdas.Selector(v)(x)));
        }
        return chain;
    }

    private static object? Terminal(IEnumerable<int> chain, string name) => name switch
    {
        "Count" => chain.Count(),
        "Any" => chain.Any(),
        "First" => chain.First(),
        "FirstOrDefault" => chain.FirstOrDefault(),
        "Last" => chain.Last(),
        "LastOrDefault" => chain.LastOrDefault(),
        _ when name.StartsWith("Contains", StringComparison.Ordinal) => chain.Contains(Argument(name)!.Value),
        _ when name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal) => chain.ElementAtOrDefault(Argument(name)!.Value),
        _ => chain.ElementAt(Argument(name)!.Value),
    };

    private static void Compare(
        Program program, (string Shape, StaticSource Lead, StaticSource Second, string Name) run,
        (int[] First, int[] Other) data, List<string> found)
    {
        var expectedTrace = new List<string>();
        var chain = Lead(run.Shape, run.Lead, data.First, expectedTrace)
            .Concat(RulesDifferential.Make(run.Second == StaticSource.Array ? Runtime.Array : Runtime.List, data.Other, expectedTrace));
        var expected = RulesDifferential.Answer(() => Terminal(chain, run.Name), expectedTrace);
        var trace = new List<string>();
        var shape = run.Shape;
        object? Slot(SlotId id, object?[] values)
        {
            var value = (int)values[0]!;
            return shape[id.Value] == 'W'
                ? RulesDifferential.Traced(trace, $"w{id.Value}({value})", Lambdas.Predicate(id.Value)(value))
                : RulesDifferential.Traced(trace, $"s{id.Value}({value})", Lambdas.Selector(id.Value)(value));
        }
        var first = RulesDifferential.Make(run.Lead == StaticSource.Array ? Runtime.Array : Runtime.List, data.First, trace);
        var second = RulesDifferential.Make(run.Second == StaticSource.Array ? Runtime.Array : Runtime.List, data.Other, trace);
        List<object?> arguments = [first, second];
        if (Argument(run.Name) is { } value) arguments.Add(value);
        var actual = RulesDifferential.Answer(() => new Interpreter(program, [.. arguments], Slot).Run(), trace);
        if (expected == actual || found.Count >= 12) return;
        found.Add($"{run.Shape} {run.Lead} {run.Second} {run.Name} [{string.Join(",", data.First)}] [{string.Join(",", data.Other)}]: linq {expected} / program {actual}");
    }
}
