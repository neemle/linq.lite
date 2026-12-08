#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 2e: ToHashSet and ToDictionary (key selector, key and element selector, with a comparer) behind Where and Select stages and over a source itself, and SequenceEqual on a source itself, over sequences of every length around one, with traced
// lambdas and a traced comparer so that a lambda or a comparison made twice, not at all or in the other order shows in the log: a duplicate key, a null key and an empty source are the exceptions and the shortcut of ToDictionary.
internal static partial class Program
{
    private sealed class HdEquality<T> : IEqualityComparer<T>
    {
        public bool Equals(T? x, T? y)
        {
            FamilyLog.Log.Add("e" + x + "," + y);
            return EqualityComparer<T>.Default.Equals(x, y);
        }

        public int GetHashCode(T value)
        {
            FamilyLog.Log.Add("h" + value);
            return EqualityComparer<T>.Default.GetHashCode(value!);
        }
    }

    private static int HdKey(int x) { FamilyLog.Log.Add("k" + x); return x % 4; }

    private static int HdUnique(int x) { FamilyLog.Log.Add("u" + x); return x * 3; }

    private static string? HdText(int x) { FamilyLog.Log.Add("t" + x); return x == 7 ? null : "k" + x; }

    private static int HdElement(int x) { FamilyLog.Log.Add("v" + x); return x + 100; }

    [CorpusEntry] static void HashSetDictionarySequenceEqual()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4, 4 }, new[] { 3, 6, 9 }, new[] { 2, 3, 4, 5 }, new[] { 4, 3, 5, 3, 4 }, new[] { 1, 7, 2 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            IEnumerable<int> seq = a;
            Outcome($"hds-hashset-where-{id}", () => Show(a.Where(x => x > 2).ToHashSet())); Value($"hds-hashset-where-log-{id}", TakeLog());
            Outcome($"hds-hashset-select-comparer-{id}", () => Show(a.Select(x => x % 3).ToHashSet(new HdEquality<int>()))); Value($"hds-hashset-select-comparer-log-{id}", TakeLog());
            Outcome($"hds-hashset-select-text-{id}", () => Show(a.Select(x => HdText(x)).ToHashSet())); Value($"hds-hashset-select-text-log-{id}", TakeLog());
            Outcome($"hds-hashset-list-where-select-{id}", () => Show(list.Where(x => x != 4).Select(x => x * 2).ToHashSet())); Value($"hds-hashset-list-where-select-log-{id}", TakeLog());
            Outcome($"hds-hashset-sequence-{id}", () => Show(seq.Where(x => x > 1).ToHashSet(new HdEquality<int>()))); Value($"hds-hashset-sequence-log-{id}", TakeLog());

            Outcome($"hds-dict-key-{id}", () => Show(a.ToDictionary(x => HdKey(x)))); Value($"hds-dict-key-log-{id}", TakeLog());
            Outcome($"hds-dict-unique-{id}", () => Show(a.ToDictionary(x => HdUnique(x)))); Value($"hds-dict-unique-log-{id}", TakeLog());
            Outcome($"hds-dict-key-element-{id}", () => Show(a.ToDictionary(x => HdUnique(x), x => HdElement(x)))); Value($"hds-dict-key-element-log-{id}", TakeLog());
            Outcome($"hds-dict-comparer-{id}", () => Show(a.ToDictionary(x => HdUnique(x), new HdEquality<int>()))); Value($"hds-dict-comparer-log-{id}", TakeLog());
            Outcome($"hds-dict-key-element-comparer-{id}", () => Show(list.ToDictionary(x => HdUnique(x), x => HdElement(x), new HdEquality<int>()))); Value($"hds-dict-key-element-comparer-log-{id}", TakeLog());
            Outcome($"hds-dict-text-key-{id}", () => Show(a.ToDictionary(x => HdText(x)!))); Value($"hds-dict-text-key-log-{id}", TakeLog());
            Outcome($"hds-dict-where-{id}", () => Show(a.Where(x => x > 2).ToDictionary(x => HdUnique(x)))); Value($"hds-dict-where-log-{id}", TakeLog());
            Outcome($"hds-dict-select-{id}", () => Show(a.Select(x => x + 1).ToDictionary(x => HdUnique(x), x => HdElement(x)))); Value($"hds-dict-select-log-{id}", TakeLog());
            Outcome($"hds-dict-select-duplicate-{id}", () => Show(a.Select(x => x + 1).ToDictionary(x => HdKey(x)))); Value($"hds-dict-select-duplicate-log-{id}", TakeLog());
            Outcome($"hds-dict-list-select-comparer-{id}", () => Show(list.Select(x => x * 2).ToDictionary(x => HdUnique(x), new HdEquality<int>()))); Value($"hds-dict-list-select-comparer-log-{id}", TakeLog());
            Outcome($"hds-dict-list-where-select-{id}", () => Show(list.Where(x => x != 4).Select(x => x - 1).ToDictionary(x => HdUnique(x), x => HdElement(x)))); Value($"hds-dict-list-where-select-log-{id}", TakeLog());
            Outcome($"hds-dict-sequence-select-{id}", () => Show(seq.Select(x => x + 2).ToDictionary(x => HdUnique(x)))); Value($"hds-dict-sequence-select-log-{id}", TakeLog());
        }
        var firsts = new[] { new int[0], new[] { 1 }, new[] { 1, 2, 3 }, new[] { 3, 2, 1 } };
        var seconds = new[] { new int[0], new[] { 1 }, new[] { 1, 2, 3 }, new[] { 1, 2 }, new[] { 1, 2, 3, 4 }, new[] { 1, 2, 4 } };
        foreach (var f in firsts)
            foreach (var s in seconds)
            {
                var id = (f.Length == 0 ? "empty" : string.Join("_", f)) + "-" + (s.Length == 0 ? "empty" : string.Join("_", s));
                var fl = new List<int>(f);
                var sl = new List<int>(s);
                IEnumerable<int> fe = f;
                IEnumerable<int> se = s;
                Outcome($"hds-seq-arrays-{id}", () => Show(f.SequenceEqual(s))); Value($"hds-seq-arrays-log-{id}", TakeLog());
                Outcome($"hds-seq-lists-comparer-{id}", () => Show(fl.SequenceEqual(sl, new HdEquality<int>()))); Value($"hds-seq-lists-comparer-log-{id}", TakeLog());
                Outcome($"hds-seq-array-list-{id}", () => Show(f.SequenceEqual(sl))); Value($"hds-seq-array-list-log-{id}", TakeLog());
                Outcome($"hds-seq-enumerables-comparer-{id}", () => Show(fe.SequenceEqual(se, new HdEquality<int>()))); Value($"hds-seq-enumerables-comparer-log-{id}", TakeLog());
                Outcome($"hds-seq-enumerable-array-{id}", () => Show(fe.SequenceEqual(s))); Value($"hds-seq-enumerable-array-log-{id}", TakeLog());
            }
    }
}
