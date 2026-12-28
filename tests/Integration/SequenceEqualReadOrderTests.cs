using Xunit;

namespace LinqLite.Integration.Tests;

// SequenceEqual reads the element of the first source where System.Linq does: behind a link before it moves the
// second one, from a bare source after (LINQ-611, LINQ-658).
public sealed class SequenceEqualReadOrderTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        var rows = new Rows();
        Row(() => rows.Skip(1).SequenceEqual(Seq(2, 3)));
        Row(() => rows.Take(2).SequenceEqual(Seq(1, 9)));
        var array = new[] { 1, 2, 3 };
        Row(() => array.Skip(1).SequenceEqual(Writing(array)));
        var bare = new[] { 1, 2, 3 };
        Row(() => bare.SequenceEqual(Overwriting(bare)));
        IEnumerable<int> traced = new Traced();
        Row(() => traced.SequenceEqual(Seq(1, 2)));

        static void Row(Func<bool> run) => Console.WriteLine(" " + run());
        static IEnumerable<int> Overwriting(int[] array)
        {
            array[0] = 9;
            yield return 9;
            yield return 2;
            yield return 3;
        }
        static IEnumerable<int> Seq(params int[] items)
        {
            foreach (var item in items) { Console.Write("m" + item + " "); yield return item; }
        }
        static IEnumerable<int> Writing(int[] array)
        {
            array[1] = 7;
            yield return 2;
            array[2] = 8;
            yield return 3;
        }

        sealed class Rows : IList<int>
        {
            public int this[int index] { get { Console.Write("i" + index + " "); return index + 1; } set { } }
            public int Count => 3;
            public bool IsReadOnly => true;
            public IEnumerator<int> GetEnumerator() => throw new NotSupportedException();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public bool Contains(int item) => false;
            public void CopyTo(int[] array, int arrayIndex) => throw new NotSupportedException();
            public int IndexOf(int item) => -1;
            public void Insert(int index, int item) => throw new NotSupportedException();
            public bool Remove(int item) => false;
            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        sealed class Traced : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() => new Walk();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private sealed class Walk : IEnumerator<int>
            {
                private int _at;
                public int Current { get { Console.Write("c" + _at + " "); return _at; } }
                object IEnumerator.Current => Current;
                public bool MoveNext() => ++_at <= 2;
                public void Reset() { }
                public void Dispose() { }
            }
        }
        """;

    [Fact]
    public void TheElementIsReadWhereSystemLinqReadsIt() =>
        Parity.Intercepted(Program, left: ["SequenceEqual RootTypeNotSupported"]);
}
