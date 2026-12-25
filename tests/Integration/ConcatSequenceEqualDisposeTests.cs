using Xunit;

namespace LinqLite.Integration.Tests;

// SequenceEqual disposes the second enumerator before the one the joined sequence is walking.
public sealed class ConcatSequenceEqualDisposeTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        var first = new Box("a", 1, 2);
        var second = new Box("b", 3, 4);
        var opened = new Walked("s", 3, 4);
        int[] array = { 3, 4 };
        foreach (var items in new[] { new[] { 9 }, new[] { 1, 9 }, new[] { 1, 2, 9 }, new[] { 1, 2, 3, 4 },
            new[] { 1, 2, 3, 4, 5 } })
        {
            var other = new Walked("o", items);
            Write(() => first.Concat(second).SequenceEqual(other));
            Write(() => first.Concat(opened).SequenceEqual(other));
            Write(() => first.Concat(array).SequenceEqual(other));
            Write(() => opened.Concat(second).SequenceEqual(other));
            Write(() => first.Append(3).SequenceEqual(other));
            Write(() => first.Concat(second).SequenceEqual(other, new Refusing()));
        }

        static void Write(Func<bool> run)
        {
            try { Console.WriteLine(run()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }

        sealed class Refusing : IEqualityComparer<int>
        {
            public bool Equals(int x, int y) => x == 2 ? throw new InvalidOperationException() : x == y;
            public int GetHashCode(int value) => value;
        }

        sealed class Cursor(string name, int[] items) : IEnumerator<int>
        {
            private int _at = -1;
            public int Current => items[_at];
            object IEnumerator.Current => Current;
            public bool MoveNext() { Console.Write(name + "m "); return ++_at < items.Length; }
            public void Reset() { }
            public void Dispose() => Console.Write(name + "d ");
        }

        sealed class Walked(string name, params int[] items) : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() { Console.Write(name + "g "); return new Cursor(name, items); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Box(string name, params int[] items) : ICollection<int>
        {
            public int Count => items.Length;
            public bool IsReadOnly => true;
            public void Add(int item) { }
            public void Clear() { }
            public bool Contains(int item) => Array.IndexOf(items, item) >= 0;
            public void CopyTo(int[] array, int index) => items.CopyTo(array, index);
            public bool Remove(int item) => false;
            public IEnumerator<int> GetEnumerator() { Console.Write(name + "g "); return new Cursor(name, items); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """;

    [Fact]
    public void EveryEarlyEndDisposesInTheOrderOfSystemLinq() => Parity.Intercepted(Program);
}
