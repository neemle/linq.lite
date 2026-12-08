#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 3: First, Last and their default and predicate forms over an ordering, which the BCL answers by one scan with a CachingComparer chain (the key selectors of the later keys run only for ties), and what follows from it.
internal static partial class Program
{
    static void BatchB3()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9, 6 };
        var la = new List<int>(a);
        IEnumerable<int> ea = a;
        string[] words = { "pear", "fig", "apple", "kiwi", "plum", "date", "lime" };
        var rev = new ReverseComparerB1<int>();
        var revS = new ReverseComparerB1<string>();
        int[] none = new int[0];
        Outcome("b3-thenby-first", () => Show(a.OrderBy(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).First())); Value("b3-thenby-first-log", TakeLog());
        Outcome("b3-thenby-last", () => Show(a.OrderBy(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).Last())); Value("b3-thenby-last-log", TakeLog());
        Outcome("b3-thenby-firstordefault", () => Show(a.OrderByDescending(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).FirstOrDefault())); Value("b3-thenby-firstordefault-log", TakeLog());
        Outcome("b3-thenby-lastordefault", () => Show(la.OrderByDescending(x => T("k0", x % 3)).ThenByDescending(x => T("k1", x)).LastOrDefault())); Value("b3-thenby-lastordefault-log", TakeLog());
        Outcome("b3-thenby-firstordefault-default", () => Show(a.OrderByDescending(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).FirstOrDefault(-1))); Value("b3-thenby-firstordefault-default-log", TakeLog());
        Outcome("b3-thenby-firstordefault-default-empty", () => Show(none.OrderBy(x => x % 3).ThenBy(x => x).FirstOrDefault(-1)));
        Outcome("b3-thenby-lastordefault-default-empty", () => Show(none.OrderBy(x => x % 3).ThenBy(x => x).LastOrDefault(-1)));
        Outcome("b3-thenby-first-empty", () => Show(none.OrderBy(x => x % 3).ThenBy(x => x).First()));
        Outcome("b3-thenby-last-empty", () => Show(none.OrderBy(x => x % 3).ThenBy(x => x).Last()));
        Outcome("b3-thenby-last-pred", () => Show(a.OrderByDescending(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).Last(v => T("p", v) > 3))); Value("b3-thenby-last-pred-log", TakeLog());
        Outcome("b3-thenby-lastordefault-pred-default", () => Show(a.OrderBy(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("b3-thenby-lastordefault-pred-default-log", TakeLog());
        Outcome("b3-thenby-last-pred-none", () => Show(a.OrderBy(x => x % 3).ThenBy(x => x).Last(v => v > 100)));
        Outcome("b3-three-keys-first", () => Show(a.OrderBy(x => T("k0", x % 2)).ThenBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).First())); Value("b3-three-keys-first-log", TakeLog());
        Outcome("b3-three-keys-last", () => Show(a.OrderBy(x => T("k0", x % 2)).ThenBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).Last())); Value("b3-three-keys-last-log", TakeLog());
        Outcome("b3-thenby-comparers-first", () => Show(a.OrderBy(x => T("k0", x % 4), rev).ThenBy(x => T("k1", x), rev).First())); Value("b3-thenby-comparers-first-log", TakeLog());
        Outcome("b3-thenby-comparers-last", () => Show(la.OrderBy(x => T("k0", x % 4), rev).ThenByDescending(x => T("k1", x), rev).Last())); Value("b3-thenby-comparers-last-log", TakeLog());
        Outcome("b3-one-key-comparer-first", () => Show(a.OrderBy(x => T("k0", x % 4), rev).First())); Value("b3-one-key-comparer-first-log", TakeLog());
        Outcome("b3-one-key-comparer-last", () => Show(a.OrderBy(x => T("k0", x % 4), rev).Last())); Value("b3-one-key-comparer-last-log", TakeLog());
        Outcome("b3-one-key-comparer-desc-first", () => Show(a.OrderByDescending(x => T("k0", x % 4), rev).FirstOrDefault())); Value("b3-one-key-comparer-desc-first-log", TakeLog());
        Outcome("b3-one-key-comparer-desc-last", () => Show(a.OrderByDescending(x => T("k0", x % 4), rev).LastOrDefault())); Value("b3-one-key-comparer-desc-last-log", TakeLog());
        Outcome("b3-one-key-last-pred", () => Show(a.OrderBy(x => T("k0", x % 4)).Last(v => T("p", v) > 2))); Value("b3-one-key-last-pred-log", TakeLog());
        Outcome("b3-one-key-last-pred-comparer", () => Show(a.OrderBy(x => T("k0", x % 4), rev).LastOrDefault(v => T("p", v) > 2, -9))); Value("b3-one-key-last-pred-comparer-log", TakeLog());
        Outcome("b3-order-comparer-first", () => Show(a.Order(rev).First())); Value("b3-order-comparer-first-log", TakeLog());
        Outcome("b3-order-comparer-last", () => Show(a.OrderDescending(rev).Last())); Value("b3-order-comparer-last-log", TakeLog());
        Outcome("b3-where-orderby-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k0", x % 3)).First())); Value("b3-where-orderby-first-log", TakeLog());
        Outcome("b3-where-orderby-last", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k0", x % 3)).Last())); Value("b3-where-orderby-last-log", TakeLog());
        Outcome("b3-where-orderby-firstordefault-default", () => Show(a.Where(x => T("w", x) > 100).OrderBy(x => T("k0", x)).FirstOrDefault(-9))); Value("b3-where-orderby-firstordefault-default-log", TakeLog());
        Outcome("b3-where-orderby-lastordefault-default-hit", () => Show(la.Where(x => T("w", x) > 1).OrderByDescending(x => T("k0", x)).LastOrDefault(-9))); Value("b3-where-orderby-lastordefault-default-hit-log", TakeLog());
        Outcome("b3-where-thenby-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k0", x % 3)).ThenBy(x => T("k1", x)).First())); Value("b3-where-thenby-first-log", TakeLog());
        Outcome("b3-select-orderby-last", () => Show(a.Select(x => T("s", x) * 2).OrderBy(x => T("k0", x % 5)).ThenBy(x => x).Last())); Value("b3-select-orderby-last-log", TakeLog());
        Outcome("b3-where-thenby-last-pred", () => Show(a.Where(x => x > 1).OrderBy(x => x % 3).ThenBy(x => x).Last(v => v % 2 == 0)));
        Outcome("b3-enum-orderby-first", () => Show(ea.Where(x => x > 0).OrderByDescending(x => T("k0", x % 3)).First())); Value("b3-enum-orderby-first-log", TakeLog());
        Outcome("b3-strings-thenby-first", () => Show(words.OrderBy(w => w.Length).ThenBy(w => w, StringComparer.Ordinal).First()));
        Outcome("b3-strings-thenby-last", () => Show(words.OrderByDescending(w => w.Length).ThenBy(w => w, StringComparer.OrdinalIgnoreCase).Last()));
        Outcome("b3-strings-comparer-rev", () => Show(words.OrderBy(w => w, revS).First()));
        Outcome("b3-null-source", () => Show(((int[])null!).OrderBy(x => x).ThenBy(x => x).First()));
        Outcome("b3-null-source-where", () => Show(((int[])null!).Where(x => x > 1).OrderBy(x => x).First()));
    }
}
