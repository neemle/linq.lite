using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatLeadDifferential
{
    private static readonly string[] Shapes = ["W", "S", "WS", "SW"];

    private static readonly StaticSource[] Kinds = [StaticSource.Array, StaticSource.List];

    private static readonly StaticSource[] Leads =
        [StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList, StaticSource.UserSealedCollection];

    private static readonly string[] Names =
    [
        "Count", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt-1", "ElementAt0", "ElementAt2",
        "ElementAt9", "ElementAtOrDefault2", "ElementAtOrDefault9", "Contains3", "Contains99", "ToArray", "ToList",
    ];

    private static readonly int[][] Items = [[], [3], [1, 2, 3, 4, 5, 6]];

    internal static void NegativeIndexMeetsNoOperand()
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var lead in Kinds)
                foreach (var name in new[] { "ElementAtMin", "ElementAtOrDefaultMin" })
                {
                    var program = Compiled(shape, lead, StaticSource.List, name, found);
                    if (program == null) continue;
                    foreach (var first in Items.Skip(1))
                        foreach (var other in Items)
                            Compare(
                                program, (shape, lead, StaticSource.List, name), (first, other), found,
                                (null, Runtime.LargeList));
                }
        var shown = string.Join(Environment.NewLine, found.Take(12));
        Harness.Require(found.Count == 0, found.Count + " differences: " + shown);
    }

    private static readonly Runtime[] Reporting =
        [Runtime.LargeList, Runtime.CountingList, Runtime.NegativeOne, Runtime.NegativeTwo, Runtime.NegativeThree];

    internal static void AnyReadsTheSecondCount()
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var lead in Kinds)
            {
                var program = Compiled(shape, lead, StaticSource.List, "Any", found);
                if (program == null) continue;
                foreach (var runtime in Reporting)
                    foreach (var first in shape == "S" ? Items : Items.Skip(2))
                        foreach (var other in Items)
                            Compare(
                                program, (shape, lead, StaticSource.List, "Any"), (first, other), found,
                                (null, runtime));
            }
        var shown = string.Join(Environment.NewLine, found.Take(12));
        Harness.Require(found.Count == 0, found.Count + " differences: " + shown);
    }

    private static readonly string[] Reported =
    [
        "Count", "First", "FirstOrDefault", "Last", "LastOrDefault", "Contains3", "Contains99", "ToArray", "ToList",
    ];

    internal static void LyingSecondsEqualLinq() => Lying(Leads, Reporting, runtime => (null, runtime));

    internal static void LyingLeadsEqualLinq() =>
        Lying([StaticSource.List], [.. Reporting, Runtime.DispatchList], runtime => (runtime, null));

    private static void Lying(
        StaticSource[] leads, Runtime[] runtimes, Func<Runtime, (Runtime? Lead, Runtime? Second)> classes)
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var lead in leads)
                foreach (var name in Reported)
                {
                    var program = Compiled(shape, lead, StaticSource.List, name, found);
                    if (program == null) continue;
                    foreach (var runtime in runtimes)
                        foreach (var first in Items)
                            foreach (var other in Items)
                                Compare(
                                    program, (shape, lead, StaticSource.List, name), (first, other), found,
                                    classes(runtime));
                }
        var shown = string.Join(Environment.NewLine, found.Take(12));
        Harness.Require(found.Count == 0, found.Count + " differences: " + shown);
    }

    internal static void EqualsLinq()
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var lead in Leads)
                foreach (var second in Kinds)
                    foreach (var name in Names)
                    {
                        var program = Compiled(shape, lead, second, name, found);
                        if (program == null) continue;
                        foreach (var runtime in Seconds(second))
                            foreach (var first in Items)
                                foreach (var other in Items)
                                    Compare(program, (shape, lead, second, name), (first, other), found, (null, runtime));
                    }
        var shown = string.Join(Environment.NewLine, found.Take(12));
        Harness.Require(found.Count == 0, found.Count + " differences: " + shown);
    }

    private static Program? Compiled(
        string shape, StaticSource lead, StaticSource second, string name, List<string> found)
    {
        var builder = PlanBuilder.From(Plan(lead));
        foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(new ElementType("int"));
        builder.Concat(Plan(second));
        var plan = name switch
        {
            "Count" => builder.Count(),
            "Any" => builder.Any(),
            "First" => builder.First(),
            "FirstOrDefault" => builder.First(true),
            "Last" => builder.Last(),
            "LastOrDefault" => builder.Last(true),
            "ToArray" => builder.ToArray(),
            "ToList" => builder.ToList(),
            _ when name.StartsWith("Contains", StringComparison.Ordinal) => builder.Contains(),
            _ => builder.ElementAt(name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal)),
        };
        if (SiteCompiler.Compile(plan) is Compiled outcome) return outcome.Program;
        found.Add($"declined {shape} {lead} {second} {name}");
        return null;
    }

    private static Runtime[] Seconds(StaticSource kind) =>
        kind == StaticSource.Array ? [Runtime.Array] : [Runtime.List, Runtime.DispatchList];

    private static Source Plan(StaticSource kind) => new PlanSpec(kind, "", 0, "Count", 0).PlanSource;

    private static Runtime Class(StaticSource kind) => kind switch
    {
        StaticSource.Array => Runtime.Array,
        StaticSource.UserSealedIList => Runtime.ReadOnlyList,
        StaticSource.UserSealedCollection => Runtime.TracedCollection,
        _ => Runtime.List,
    };

    private static int? Argument(string name) => name switch
    {
        "ElementAt-1" => -1,
        "ElementAtMin" or "ElementAtOrDefaultMin" => int.MinValue,
        "ElementAt0" => 0,
        "ElementAt2" or "ElementAtOrDefault2" => 2,
        "ElementAt9" or "ElementAtOrDefault9" => 9,
        "Contains3" => 3,
        "Contains99" => 99,
        _ => null,
    };

    private static IEnumerable<int> Lead(string shape, Runtime kind, int[] data, List<string> trace)
    {
        IEnumerable<int> chain = RulesDifferential.Make(kind, data, trace);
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

    private static string Described(object? answer) => RulesDifferential.Text(CollectionDifferential.Describe(answer));

    private static object? Terminal(IEnumerable<int> chain, string name) => name switch
    {
        "Count" => chain.Count(),
        "Any" => chain.Any(),
        "First" => chain.First(),
        "FirstOrDefault" => chain.FirstOrDefault(),
        "Last" => chain.Last(),
        "LastOrDefault" => chain.LastOrDefault(),
        "ToArray" => chain.ToArray(),
        "ToList" => chain.ToList(),
        _ when name.StartsWith("Contains", StringComparison.Ordinal) => chain.Contains(Argument(name)!.Value),
        _ when name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal) =>
            chain.ElementAtOrDefault(Argument(name)!.Value),
        _ => chain.ElementAt(Argument(name)!.Value),
    };

    private static void Compare(
        Program program, (string Shape, StaticSource Lead, StaticSource Second, string Name) run,
        (int[] First, int[] Other) data, List<string> found,
        (Runtime? Lead, Runtime? Second) classes = default)
    {
        var secondClass = classes.Second ?? Class(run.Second);
        var leadClass = classes.Lead ?? Class(run.Lead);
        var expectedTrace = new List<string>();
        var other = RulesDifferential.Make(secondClass, data.Other, expectedTrace);
        var chain = Lead(run.Shape, leadClass, data.First, expectedTrace).Concat(other);
        var expected = RulesDifferential.Answer(() => Described(Terminal(chain, run.Name)), expectedTrace);
        var trace = new List<string>();
        var shape = run.Shape;
        object? Slot(SlotId id, object?[] values)
        {
            var value = (int)values[0]!;
            return shape[id.Value] == 'W'
                ? RulesDifferential.Traced(trace, $"w{id.Value}({value})", Lambdas.Predicate(id.Value)(value))
                : RulesDifferential.Traced(trace, $"s{id.Value}({value})", Lambdas.Selector(id.Value)(value));
        }
        var first = RulesDifferential.Make(leadClass, data.First, trace);
        var second = RulesDifferential.Make(secondClass, data.Other, trace);
        List<object?> arguments = [first, second];
        if (Argument(run.Name) is { } value) arguments.Add(value);
        var actual = RulesDifferential.Answer(() => Described(new Interpreter(program, [.. arguments], Slot).Run()), trace);
        if (expected == actual || found.Count >= 12) return;
        var site = $"{run.Shape} {run.Lead}/{leadClass} {run.Second}/{secondClass} {run.Name}";
        var items = $"[{string.Join(",", data.First)}] [{string.Join(",", data.Other)}]";
        found.Add($"{site} {items}: linq {expected} / program {actual}");
    }
}
