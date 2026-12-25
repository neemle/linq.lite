using Xunit;

namespace LinqLite.Integration.Tests;

// SequenceEqual reads the element of the first source before it moves the second one (LINQ-611).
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

        static void Row(Func<bool> run) => Console.WriteLine(" " + run());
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
        """;

    [Fact]
    public void TheElementIsReadBeforeTheSecondIsMoved() => Parity.Intercepted(Program);
}
