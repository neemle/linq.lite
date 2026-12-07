#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20: framework comparers (StringComparer.X, EqualityComparer<T>.Default) as arguments of a chain. A read of such a static member has no effect, so it may be evaluated ahead of the call;
// the comparer calls themselves are the BCL's (Equals(element, value) for Contains, the set's own hashing for ToHashSet, Distinct, GroupBy and the joins).
internal static partial class Program
{
    static void Batch20Comparers()
    {
        string[] names = { "b", "B", "a", "A", "c", "b" };
        string[] others = { "B", "d", "a" };
        Outcome("cmp-distinct-array", () => Show(names.Distinct(StringComparer.OrdinalIgnoreCase))); // fallback
        Outcome("cmp-distinct-where", () => Show(names.Where(n => n != "c").Distinct(StringComparer.OrdinalIgnoreCase).ToArray())); // fallback
        Outcome("cmp-contains-array", () => Show(names.Contains("C", StringComparer.OrdinalIgnoreCase)));
        Outcome("cmp-contains-select", () => Show(names.Select(n => n + "!").Contains("C!", StringComparer.OrdinalIgnoreCase))); // fallback
        Outcome("cmp-contains-default", () => Show(names.Where(n => n.Length == 1).Contains("a", EqualityComparer<string>.Default))); // fallback
        Outcome("cmp-tohashset-where", () => Show(names.Where(n => n.Length == 1).ToHashSet(StringComparer.OrdinalIgnoreCase))); // fallback
        Outcome("cmp-tohashset-array", () => Show(names.ToHashSet(StringComparer.OrdinalIgnoreCase))); // fallback
        Outcome("cmp-groupby", () => Show(names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("cmp-groupby-count", () => Show(names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("cmp-join", () => Show(names.Join(others, n => n, o => o, (n, o) => n + o, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("cmp-join-count", () => Show(names.Join(others, n => n, o => o, (n, o) => n + o, StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("cmp-except", () => Show(names.Except(others, StringComparer.OrdinalIgnoreCase).ToArray())); // fallback
        Outcome("cmp-intersect-count", () => Show(names.Intersect(others, StringComparer.OrdinalIgnoreCase).Count())); // fallback
        Outcome("cmp-todictionary", () => Show(names.Distinct().ToDictionary(n => n, StringComparer.OrdinalIgnoreCase).Count)); // fallback
    }
}
