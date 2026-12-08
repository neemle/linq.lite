// The properties of section 8.5, over the facts of one rendered and re-parsed document. A property returns what it finds wrong; no list means the property holds.
internal static class Properties
{
    public static List<string> All(Facts facts, IEnumerable<string> fragments)
    {
        var found = new List<string>();
        found.AddRange(GotosAndLabels(facts));
        var own = FragmentNames(fragments);
        found.AddRange(UniqueNames(facts, own));
        found.AddRange(DeclaredBeforeUse(facts));
        found.AddRange(GeneratedNamesStartWithUnderscores(facts, own));
        found.AddRange(NoLinq(facts));
        found.AddRange(FragmentsOnce(facts, fragments));
        return found;
    }

    public static IEnumerable<string> GotosAndLabels(Facts facts)
    {
        foreach (var target in facts.Gotos.Distinct().Where(g => !facts.Labels.Contains(g))) yield return $"goto {target} has no label";
        foreach (var label in facts.Labels.Where(l => !facts.Gotos.Contains(l))) yield return $"label {label} has no goto";
        foreach (var label in facts.Labels.GroupBy(l => l).Where(g => g.Count() > 1)) yield return $"label {label.Key} is declared {label.Count()} times";
    }

    public static IEnumerable<string> UniqueNames(Facts facts, HashSet<string>? own = null) =>
        facts.Declared.Where(n => own?.Contains(n) != true).GroupBy(n => n).Where(g => g.Count() > 1).Select(g => $"{g.Key} is declared {g.Count()} times");

    public static IEnumerable<string> DeclaredBeforeUse(Facts facts) => facts.Undeclared.Distinct().Select(n => $"{n} is used before it is declared");

    /// <summary>The names the front's own fragments declare (the parameters of an inlined lambda); they are the user's text and are not the emitter's names.</summary>
    public static HashSet<string> FragmentNames(IEnumerable<string> fragments) =>
        [.. fragments.SelectMany(f => Facts.Of("internal static class C { internal static void M() {\n" + f + "\n} }").Declared)];

    public static IEnumerable<string> GeneratedNamesStartWithUnderscores(Facts facts, HashSet<string>? own = null) =>
        facts.Declared.Concat(facts.Labels).Where(n => !n.StartsWith("__", StringComparison.Ordinal) && own?.Contains(n) != true).Select(n => $"{n} does not start with two underscores");

    public static IEnumerable<string> NoLinq(Facts facts) =>
        facts.Text.Contains("System.Linq", StringComparison.Ordinal) || facts.Text.Contains("Enumerable.", StringComparison.Ordinal) ? ["the text refers to System.Linq"] : [];

    public static IEnumerable<string> FragmentsOnce(Facts facts, IEnumerable<string> fragments) =>
        fragments.Where(f => facts.Occurrences(f) != 1).Select(f => $"the fragment {f} appears {facts.Occurrences(f)} times");
}
