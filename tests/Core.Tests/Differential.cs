using Neemle.LinqLite.Core.Code;

// The differential oracle at unit speed (docs/design-stage-composition.md, 11.2): the same chain over the same data runs as real System.Linq with traced lambdas and as the program of the site in the interpreter. The answer (or the kind of exception) and
// the trace must be equal. A sequence source is traced too (the enumerator taken, every MoveNext, the disposal), so the claim that a Take does not ask its source for another element is checked against the BCL.
internal static class Differential
{
    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2]];

    public sealed record Outcome(string Answer, string Trace)
    {
        public override string ToString() => $"{Answer} | {Trace}";
    }

    public static Outcome Linq(SiteSpec spec, int[] data)
    {
        var trace = new List<string>();
        IEnumerable<int> chain = Source(spec.Source, data, trace);
        foreach (var step in spec.Steps) chain = Apply(chain, step, trace);
        return Answer(() => Terminal(chain, spec.Consumer), trace);
    }

    public static Outcome Interpreted(Site site, int[] data, Func<Site, Site>? mutate = null)
    {
        site = mutate == null ? site : mutate(site);
        var trace = new List<string>();
        var arguments = new List<object?> { Source(site.Spec.Source, data, trace) is var source && site.Spec.Source == SourceKind.Array ? data : source };
        foreach (var count in site.Counts) arguments.Add(count);
        object? Slot(SlotId id, object?[] values) => Call(site, id, (int)values[0]!, trace);
        return Answer(() => new Interpreter(site.Program, [.. arguments], Slot).Run(), trace);
    }

    private static IEnumerable<int> Source(SourceKind kind, int[] data, List<string> trace) => kind switch
    {
        SourceKind.Array => data,
        SourceKind.List => new List<int>(data),
        _ => new TracedSource(data, trace),
    };

    private static IEnumerable<int> Apply(IEnumerable<int> chain, StepSpec step, List<string> trace)
    {
        switch (step.Kind)
        {
            case StepKind.Where:
                var predicate = Lambdas.Predicate(step.Variant);
                return chain.Where(v => Traced(trace, $"w{step.Variant}({v})", predicate(v)));
            case StepKind.Select:
                var selector = Lambdas.Selector(step.Variant);
                return chain.Select(v => Traced(trace, $"s{step.Variant}({v})", selector(v)));
            case StepKind.Skip: return chain.Skip(Lambdas.CountValues[step.Variant]);
            default: return chain.Take(Lambdas.CountValues[step.Variant]);
        }
    }

    private static T Traced<T>(List<string> trace, string call, T value)
    {
        trace.Add($"{call}={value}");
        return value;
    }

    private static object Call(Site site, SlotId id, int value, List<string> trace)
    {
        var step = site.Slots.Single(s => s.Slot == id).Step;
        if (step.Kind == StepKind.Where) return Traced(trace, $"w{step.Variant}({value})", Lambdas.Predicate(step.Variant)(value));
        return Traced(trace, $"s{step.Variant}({value})", Lambdas.Selector(step.Variant)(value));
    }

    private static object Terminal(IEnumerable<int> chain, ConsumerKind consumer) => consumer switch
    {
        ConsumerKind.Count => chain.Count(),
        ConsumerKind.Any => chain.Any(),
        ConsumerKind.First => chain.First(),
        _ => chain.FirstOrDefault(),
    };

    private static Outcome Answer(Func<object?> run, List<string> trace)
    {
        string answer;
        try { answer = run()?.ToString() ?? "null"; }
        catch (InvalidOperationException) { answer = "InvalidOperationException"; }
        catch (ArgumentNullException) { answer = "ArgumentNullException"; }
        return new Outcome(answer, string.Join(" ", trace));
    }

    /// <summary>
    /// The sites whose answer or trace differs, with both outcomes, for the first few that differ. The BCL elides some selector calls that nothing can observe (a Select before a Skip or before Any over a list; the elisions of section 3.6 are rules of later
    /// PRs), so the comparison is exact for the source events and the predicates, and for a selector it requires that every call the BCL made is a call of the program, in the same order (the program may call more until its rules model the elision).
    /// </summary>
    public static List<string> Mismatches(IEnumerable<SiteSpec> specs, Func<Site, Site>? mutate = null, int limit = 8)
    {
        var found = new List<string>();
        var count = 0;
        foreach (var spec in specs)
        {
            var site = TrivialSite.Build(spec);
            foreach (var data in Data)
            {
                var expected = Linq(spec, data);
                var actual = Interpreted(site, data, mutate);
                if (Agree(expected, actual)) continue;
                count++;
                if (found.Count < limit) found.Add($"{spec} over [{string.Join(",", data)}]: linq {expected} / program {actual}");
            }
        }
        if (count > found.Count) found.Add($"... {count} differences in all");
        return found;
    }

    public static bool Agree(Outcome expected, Outcome actual)
    {
        if (expected.Answer != actual.Answer) return false;
        var linq = expected.Trace.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var program = actual.Trace.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!linq.Where(e => !IsSelector(e)).SequenceEqual(program.Where(e => !IsSelector(e)))) return false;
        return IsSubsequence(linq.Where(IsSelector), program.Where(IsSelector).ToList());
    }

    private static bool IsSelector(string entry) => entry.StartsWith('s') && entry.Contains('(');

    private static bool IsSubsequence(IEnumerable<string> part, List<string> whole)
    {
        var at = 0;
        foreach (var entry in part)
        {
            while (at < whole.Count && whole[at] != entry) at++;
            if (at == whole.Count) return false;
            at++;
        }
        return true;
    }
}
