using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatDifferential
{
    internal static readonly StaticSource[] Kinds =
        [StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList];

    private static readonly int[][] Items = [[], [7], [1, 2, 3]];

    internal static readonly string[] Cases =
    [
        "Count", "LongCount", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt-1", "ElementAt0",
        "ElementAt2", "ElementAt9", "ElementAtOrDefault2", "ElementAtOrDefault9", "Contains3", "Contains99", "ToArray",
        "ToList",
    ];

    internal static IEnumerable<StaticSource[]> Layouts(int operands)
    {
        IEnumerable<StaticSource[]> layouts = [[]];
        for (var i = 0; i <= operands; i++)
            layouts = layouts.SelectMany(l => Kinds.Select(k => (StaticSource[])[.. l, k]));
        return layouts;
    }

    internal static IEnumerable<int[][]> Data(int parts, bool wide)
    {
        IEnumerable<int[][]> all = [[]];
        var choices = wide ? Items : Items[..1].Concat(Items[2..]).ToArray();
        for (var i = 0; i < parts; i++) all = all.SelectMany(d => choices.Select(c => (int[][])[.. d, c]));
        return all;
    }

    internal static QueryPlan Plan(StaticSource[] layout, string name)
    {
        var builder = PlanBuilder.From(new PlanSpec(layout[0], "", 0, "Count", 0).PlanSource);
        foreach (var kind in layout.Skip(1)) builder.Concat(new PlanSpec(kind, "", 0, "Count", 0).PlanSource);
        if (name.StartsWith("Contains", StringComparison.Ordinal)) return builder.Contains();
        if (name.StartsWith("ElementAt", StringComparison.Ordinal))
            return builder.ElementAt(name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal));
        return Simple(builder, name);
    }

    private static QueryPlan Simple(PlanBuilder builder, string name) => name switch
    {
        "Count" => builder.Count(),
        "LongCount" => builder.Count(false, null, true),
        "Any" => builder.Any(),
        "First" => builder.First(),
        "FirstOrDefault" => builder.First(true),
        "Last" => builder.Last(),
        "LastOrDefault" => builder.Last(true),
        "ToArray" => builder.ToArray(),
        _ => builder.ToList(),
    };

    internal static object? Argument(string name) => name switch
    {
        "ElementAt-1" => -1,
        "ElementAt0" => 0,
        "ElementAt2" or "ElementAtOrDefault2" => 2,
        "ElementAt9" or "ElementAtOrDefault9" => 9,
        "Contains3" => 3,
        "Contains99" => 99,
        _ => null,
    };

    private static IEnumerable<int> Make(
        StaticSource kind, int[] data, List<string> trace, bool derived, int place) => kind switch
        {
            StaticSource.Array => data,
            StaticSource.List => RulesDifferential.Make(derived ? Runtime.DispatchList : Runtime.List, data, trace),
            _ => new FailingList(data, trace, "none", "s" + place + ":"),
        };

    private static object? Terminal(IEnumerable<int> chain, string name)
    {
        if (name.StartsWith("Contains", StringComparison.Ordinal)) return chain.Contains((int)Argument(name)!);
        if (name.StartsWith("ElementAtOrDefault", StringComparison.Ordinal))
            return chain.ElementAtOrDefault((int)Argument(name)!);
        if (name.StartsWith("ElementAt", StringComparison.Ordinal)) return chain.ElementAt((int)Argument(name)!);
        return Simple(chain, name);
    }

    private static object? Simple(IEnumerable<int> chain, string name) => name switch
    {
        "Count" => chain.Count(),
        "LongCount" => chain.LongCount(),
        "Any" => chain.Any(),
        "First" => chain.First(),
        "FirstOrDefault" => chain.FirstOrDefault(),
        "Last" => chain.Last(),
        "LastOrDefault" => chain.LastOrDefault(),
        "ToArray" => chain.ToArray(),
        _ => chain.ToList(),
    };

    private static object? Describe(object? result) => result switch
    {
        int[] array => CollectionDifferential.Describe(array) + (Shared(array) ? " shared" : ""),
        _ => CollectionDifferential.Describe(result),
    };

    internal static Differential.Outcome Linq(StaticSource[] layout, int[][] data, string name, bool derived)
    {
        var trace = new List<string>();
        var parts = layout.Select((kind, i) => Make(kind, data[i], trace, derived, i)).ToArray();
        var chain = parts.Skip(1).Aggregate(parts[0], (left, right) => left.Concat(right));
        return RulesDifferential.Answer(() => RulesDifferential.Text(Describe(Terminal(chain, name))), trace);
    }

    private static bool Shared(int[] array) => array.Length == 0 && ReferenceEquals(array, Array.Empty<int>());

    internal static Differential.Outcome Interpreted(
        Program program, StaticSource[] layout, int[][] data, string name, bool derived)
    {
        var trace = new List<string>();
        var arguments = layout.Select((kind, i) => (object?)Make(kind, data[i], trace, derived, i)).ToList();
        if (Argument(name) is { } value) arguments.Add(value);
        var run = new Interpreter(program, [.. arguments], (_, _) => null);
        return RulesDifferential.Answer(() => RulesDifferential.Text(Describe(run.Run())), trace);
    }

    private static void Compare(
        Program program, (StaticSource[] Layout, int[][] Data, string Name, bool Derived) run, List<string> found)
    {
        var expected = Linq(run.Layout, run.Data, run.Name, run.Derived);
        var actual = Interpreted(program, run.Layout, run.Data, run.Name, run.Derived);
        if (expected == actual || found.Count >= 12) return;
        var shown = string.Join("|", run.Data.Select(d => string.Join(",", d)));
        found.Add($"{string.Join(",", run.Layout)} {run.Name} {shown}: linq {expected} / program {actual}");
    }

    internal static List<string> Mismatches(int operands, bool wide, out int compiled, bool derived = false)
    {
        var found = new List<string>();
        compiled = 0;
        foreach (var layout in Layouts(operands))
            foreach (var name in Cases)
            {
                if (SiteCompiler.Compile(Plan(layout, name)) is not Compiled outcome)
                {
                    found.Add("declined " + string.Join(",", layout) + " " + name);
                    continue;
                }
                compiled++;
                foreach (var data in Data(operands + 1, wide))
                    Compare(outcome.Program, (layout, data, name, derived), found);
            }
        return found;
    }
}
