using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// ToDictionary (batch 14): every selector and comparer form over an array, a List<T>, a derived list, an IEnumerable<T> that is a list and one that is not,
// and an instrumented ICollection<T>, then the behaviour the BCL derives from the runtime type of the source (capacity, Count, span reads of a list).
internal sealed class ItemList : List<Item> { internal ItemList(IEnumerable<Item> items) : base(items) { } }

internal sealed class TracedKeyComparer : IEqualityComparer<string>
{
    public bool Equals(string x, string y) { FamilyLog.Log.Add("eq"); return string.Equals(x, y, StringComparison.OrdinalIgnoreCase); }
    public int GetHashCode(string value) { FamilyLog.Log.Add("hash"); return StringComparer.OrdinalIgnoreCase.GetHashCode(value); }
}

internal static partial class Program
{
    static string Pairs(IEnumerable entries)
    {
        var text = new System.Text.StringBuilder();
        foreach (var entry in entries) text.Append(entry).Append(';');
        return text.ToString();
    }

    static void Dictionaries()
    {
        var rows = new Item[] { new Item("a", 1, 2), new Item("B", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3), new Item("e", 2, 1) };
        var rowList = new List<Item>(rows);
        var rowDerived = new ItemList(rows);
        IEnumerable<Item> rowListView = rowList;
        IEnumerable<Item> rowQueue = new Queue<Item>(rows);
        var rowTraced = new TracedCollection<Item>("t", rows);
        var rowNone = new Item[0];
        var noneList = new List<Item>();
        IEqualityComparer<string> ignoreCase = StringComparer.OrdinalIgnoreCase;
        IEqualityComparer<string> traceKeys = new TracedKeyComparer();
        IEqualityComparer<string> noComparer = null;
        IEqualityComparer<int> groupComparer = EqualityComparer<int>.Default;

        // Key selector only, key and element selector, with a comparer
        Value("todictionary-array-key", Pairs(rows.ToDictionary(x => x.Name)));
        Value("todictionary-array-key-element", Pairs(rows.ToDictionary(x => x.Name, x => x.Value)));
        Value("todictionary-array-key-comparer", Pairs(rows.ToDictionary(x => x.Name, ignoreCase)));
        Value("todictionary-array-key-element-comparer", Pairs(rows.ToDictionary(x => x.Name, x => x.Value, ignoreCase)));
        Value("todictionary-list-key", Pairs(rowList.ToDictionary(x => x.Name)));
        Value("todictionary-list-key-element", Pairs(rowList.ToDictionary(x => x.Name, x => x.Value)));
        Value("todictionary-list-key-comparer", Pairs(rowList.ToDictionary(x => x.Name, ignoreCase)));
        Value("todictionary-list-key-element-comparer", Pairs(rowList.ToDictionary(x => x.Name, x => x.Value, ignoreCase)));
        Value("todictionary-derived-key", Pairs(rowDerived.ToDictionary(x => x.Name))); // fallback
        Value("todictionary-derived-key-element-comparer", Pairs(rowDerived.ToDictionary(x => x.Name, x => x.Value, ignoreCase))); // fallback
        Value("todictionary-view-key", Pairs(rowListView.ToDictionary(x => x.Name)));
        Value("todictionary-view-key-element-comparer", Pairs(rowListView.ToDictionary(x => x.Name, x => x.Value, ignoreCase)));
        Value("todictionary-queue-key", Pairs(rowQueue.ToDictionary(x => x.Name)));
        Value("todictionary-queue-key-comparer", Pairs(rowQueue.ToDictionary(x => x.Name, ignoreCase)));
        Value("todictionary-queue-key-element", Pairs(rowQueue.ToDictionary(x => x.Name, x => x.Value)));
        Value("todictionary-queue-key-element-comparer", Pairs(rowQueue.ToDictionary(x => x.Name, x => x.Value, ignoreCase)));
        Value("todictionary-traced-key", Pairs(rowTraced.ToDictionary(x => x.Name))); Value("todictionary-traced-key-log", FamilyLog.Take());
        Value("todictionary-traced-key-element", Pairs(rowTraced.ToDictionary(x => x.Name, x => x.Group))); Value("todictionary-traced-key-element-log", FamilyLog.Take());
        Value("todictionary-null-comparer", Pairs(rows.ToDictionary(x => x.Name, noComparer)));
        Value("todictionary-int-key-comparer", Pairs(rows.ToDictionary(x => (int)x.Name[0], groupComparer)));
        Value("todictionary-comparer-calls", Pairs(rows.ToDictionary(x => x.Name, traceKeys))); Value("todictionary-comparer-calls-log", FamilyLog.Take());
        Value("todictionary-list-comparer-calls", Pairs(rowList.ToDictionary(x => x.Name, x => x.Value, traceKeys))); Value("todictionary-list-comparer-calls-log", FamilyLog.Take());

        // Pipelines before the terminal
        Value("todictionary-where-key", Pairs(rowList.Where(x => x.Value > 1).ToDictionary(x => x.Name)));
        Value("todictionary-select-key-element-comparer", Pairs(rowQueue.Select(x => x.Name + "!").ToDictionary(x => x, x => x.Length, ignoreCase)));
        Value("todictionary-skip-key", Pairs(rowDerived.Skip(1).ToDictionary(x => x.Name))); // fallback
        Value("todictionary-array-select-comparer", Pairs(rows.Select(x => x.Name).ToDictionary(x => x, ignoreCase)));

        // Empty sources keep the comparer; the BCL returns a dictionary built with it before reading anything else
        Value("todictionary-empty-array-comparer", ReferenceEquals(rowNone.ToDictionary(x => x.Name, ignoreCase).Comparer, ignoreCase));
        Value("todictionary-empty-list-comparer", ReferenceEquals(noneList.ToDictionary(x => x.Name, x => x.Value, ignoreCase).Comparer, ignoreCase));
        Value("todictionary-empty-queue-comparer", ReferenceEquals(new Queue<Item>().ToDictionary(x => x.Name, ignoreCase).Comparer, ignoreCase));
        Value("todictionary-empty-count", rowNone.ToDictionary(x => x.Name).Count + noneList.ToDictionary(x => x.Name).Count);

        // Errors: duplicates, null keys, null arguments, parameter names
        Outcome("todictionary-duplicate-array", () => rows.ToDictionary(x => x.Group));
        Outcome("todictionary-duplicate-list", () => rowList.ToDictionary(x => x.Group, x => x.Value));
        Outcome("todictionary-duplicate-queue", () => rowQueue.ToDictionary(x => x.Group));
        Outcome("todictionary-duplicate-comparer", () => rows.ToDictionary(x => x.Name.ToLowerInvariant() + "x", x => x.Value, ignoreCase).Count);
        Outcome("todictionary-duplicate-case", () => new[] { "a", "A" }.ToDictionary(x => x, ignoreCase));
        Outcome("todictionary-null-key", () => rows.ToDictionary(x => x.Group == 2 ? null : x.Name));
        Outcome("todictionary-null-key-list", () => rowList.ToDictionary(x => x.Group == 2 ? null : x.Name, x => x.Value));
        Outcome("todictionary-null-source-array", () => ((Item[])null).ToDictionary(x => x.Name));
        Outcome("todictionary-null-source-list", () => ((List<Item>)null).ToDictionary(x => x.Name, x => x.Value, ignoreCase));
        Outcome("todictionary-null-source-view", () => ((IEnumerable<Item>)null).ToDictionary(x => x.Name, ignoreCase));
        Func<Item, string> noKey = null; Func<Item, int> noElement = null;
        Outcome("todictionary-null-key-selector", () => rows.ToDictionary(noKey)); // fallback
        Outcome("todictionary-null-element-selector", () => rowList.ToDictionary(x => x.Name, noElement)); // fallback
        Outcome("todictionary-null-selector-empty", () => rowNone.ToDictionary(noKey)); // fallback

        // What the source runtime type changes
        Outcome("todictionary-list-selector-mutation", () => { var changing = new List<Item>(rows); return changing.ToDictionary(x => { if (x.Name == "a") changing.Add(new Item("z", 9, 9)); return x.Name; }).Count; });
        Outcome("todictionary-derived-selector-mutation", () => { var changing = new ItemList(rows); return changing.ToDictionary(x => { if (x.Name == "a") changing.Add(new Item("z", 9, 9)); return x.Name; }).Count; }); // fallback
        Outcome("todictionary-view-selector-mutation", () => { var changing = new List<Item>(rows); IEnumerable<Item> view = changing; return view.ToDictionary(x => { if (x.Name == "a") changing.Add(new Item("z", 9, 9)); return x.Name; }).Count; });
        Outcome("todictionary-array-selector-throws", () => rows.ToDictionary(x => x.Group == 2 ? throw new ReviewProbe() : x.Name));
        Outcome("todictionary-queue-selector-throws", () => rowQueue.ToDictionary(x => x.Group == 2 ? throw new ReviewProbe() : x.Name));
    }
}
