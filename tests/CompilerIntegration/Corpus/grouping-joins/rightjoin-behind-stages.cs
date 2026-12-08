#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C23 (stream C): RightJoin behind Where, Select, Skip, Take and Distinct stages (the stages in front are the outer sequence: they run in the loop that builds the lookup, after the first inner element exists), RightJoin followed by SelectMany
// or ToDictionary. RightJoin.cs (v10.0.0): RightJoinIterator reads the first inner element, then Lookup.CreateForJoin enumerates the outer sequence. The differential run compares results, exceptions and logs.
internal static partial class Program
{
    [CorpusEntry] static void BatchC23()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] none = { };
        List<int> list = new() { 5, 2, 8, 2, 3 };
        Outcome("c23-where-rightjoin", () => Show(a.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-where-rightjoin-log", TakeLog());
        Outcome("c23-select-rightjoin", () => Show(a.Select(x => T("s", x + 1)).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("c23-select-rightjoin-log", TakeLog());
        Outcome("c23-where-select-rightjoin", () => Show(a.Where(x => T("w", x) != 1).Select(x => T("s", x * 2)).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-where-select-rightjoin-log", TakeLog());
        Outcome("c23-skip-rightjoin", () => Show(a.Skip(2).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-skip-rightjoin-log", TakeLog());
        Outcome("c23-take-rightjoin", () => Show(a.Take(3).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-take-rightjoin-log", TakeLog());
        Outcome("c23-take0-rightjoin", () => Show(a.Take(0).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-take0-rightjoin-log", TakeLog());
        Outcome("c23-distinct-rightjoin", () => Show(a.Distinct().RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-distinct-rightjoin-log", TakeLog());
        Outcome("c23-distinctby-rightjoin", () => Show(a.DistinctBy(x => T("d", x % 3)).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-distinctby-rightjoin-log", TakeLog());
        Outcome("c23-where-take-rightjoin-count", () => Show(a.Where(x => T("w", x) > 1).Take(2).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("c23-where-take-rightjoin-count-log", TakeLog());
        Outcome("c23-skip-take-rightjoin-first", () => Show(a.Skip(1).Take(4).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("c23-skip-take-rightjoin-first-log", TakeLog());
        Outcome("c23-where-rightjoin-sum", () => Show(a.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("c23-where-rightjoin-sum-log", TakeLog());
        Outcome("c23-list-where-rightjoin", () => Show(list.Where(x => T("w", x) > 2).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-list-where-rightjoin-log", TakeLog());
        Outcome("c23-where-rightjoin-empty-outer", () => Show(none.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-where-rightjoin-empty-outer-log", TakeLog());
        Outcome("c23-where-rightjoin-empty-inner", () => Show(a.Where(x => T("w", x) > 1).RightJoin(none, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c23-where-rightjoin-empty-inner-log", TakeLog());
        Outcome("c23-rightjoin-selectmany", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c23-rightjoin-selectmany-log", TakeLog());
        Outcome("c23-rightjoin-selectmany-result", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SelectMany(v => new[] { v, v + 1 }, (v, w) => T("r", v + w)).ToList())); Value("c23-rightjoin-selectmany-result-log", TakeLog());
        Outcome("c23-where-rightjoin-selectmany", () => Show(a.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SelectMany(v => new[] { v, v + 1 }).Count())); Value("c23-where-rightjoin-selectmany-log", TakeLog());
        Outcome("c23-rightjoin-todictionary", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("c23-rightjoin-todictionary-log", TakeLog());
        Outcome("c23-rightjoin-todictionary-element", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v + 1)))); Value("c23-rightjoin-todictionary-element-log", TakeLog());
        Outcome("c23-where-rightjoin-todictionary", () => Show(a.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("c23-where-rightjoin-todictionary-log", TakeLog());
        Outcome("c23-rightjoin-todictionary-dup", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", y % 3)).ToDictionary(v => T("dk", v)))); Value("c23-rightjoin-todictionary-dup-log", TakeLog());
    }
}
