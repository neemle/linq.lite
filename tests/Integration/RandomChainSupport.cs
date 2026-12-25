namespace LinqLite.Integration.Tests;

// What every random program carries: the logs, the values, the user-written sources and the printer of a result.
// It calls no System.Linq, so the only chains of a program are the random ones.
internal static class RandomChainSupport
{
    public const string Source = """
        #nullable enable
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;
        using System.Text;

        namespace Fuzzed;

        internal static class Program
        {
            private static void Main()
            {
            }
        }

        public sealed record class Box(int N) : IComparable<Box>
        {
            public int CompareTo(Box? other) => Log.Compared(N, other?.N ?? -1);
        }

        public readonly record struct Pair(int A, int B) : IComparable<Pair>
        {
            public int CompareTo(Pair other) => Log.Compared(A * 3 + B, other.A * 3 + other.B);
        }

        public static class Log
        {
            private static readonly long[] Entries = new long[512];
            private static int count;
            private static ulong hash;
            private static int calls;
            private static int throwAt;

            public static void Reset(int at)
            {
                count = 0;
                hash = 0;
                calls = 0;
                throwAt = at;
            }

            public static void Add(char kind, int value)
            {
                long entry = ((long)kind << 32) | (uint)value;
                unchecked
                {
                    hash = hash * 1099511628211UL + (ulong)entry;
                }

                if (count < Entries.Length)
                {
                    Entries[count] = entry;
                }

                count++;
            }

            private static void Call(int id, int value)
            {
                Add((char)('a' + id), value);
                if (++calls == throwAt)
                {
                    throw new InvalidOperationException("thrown by the lambda");
                }
            }

            public static bool Test(int id, int value, int modulus)
            {
                Call(id, value);
                return ((value % modulus) + modulus) % modulus != 0;
            }

            public static int Map(int id, int value, int times, int plus)
            {
                Call(id, value);
                return unchecked(value * times + plus);
            }

            public static int Compared(int left, int right)
            {
                Add('<', unchecked(left * 397 + right));
                return left.CompareTo(right);
            }

            public static string Dump()
            {
                var text = new StringBuilder().Append(count).Append('#').Append(hash);
                for (var i = 0; i < count && i < 96; i++)
                {
                    text.Append(' ').Append((char)(Entries[i] >> 32)).Append(unchecked((int)Entries[i]));
                }

                return text.ToString();
            }

            public static int Code(int value) => value;

            public static int Code(long value) => unchecked((int)value);

            public static int Code(double value) => double.IsNaN(value) ? 999 : unchecked((int)value);

            public static int Code(int? value) => value ?? -999;

            public static int Code(string? value) => value is null ? -998 : int.Parse(value.AsSpan(1));

            public static int Code(Box? value) => value?.N ?? -997;

            public static int Code(Pair value) => unchecked(value.A * 3 + value.B);
        }

        public static class Mk
        {
            private static readonly string[] Strings = MakeStrings();
            private static readonly Box[] Boxes = MakeBoxes();

            private static int Slot(int code) => unchecked(code + 512) & 1023;

            private static string[] MakeStrings()
            {
                var all = new string[1024];
                for (var i = 0; i < all.Length; i++)
                {
                    all[i] = "s" + (i - 512).ToString(CultureInfo.InvariantCulture);
                }

                return all;
            }

            private static Box[] MakeBoxes()
            {
                var all = new Box[1024];
                for (var i = 0; i < all.Length; i++)
                {
                    all[i] = new Box(i - 512);
                }

                return all;
            }

            public static int I(int code) => code;

            public static long L(int code) => code;

            public static double D(int code) => code == 5 ? double.NaN : code;

            public static int? N(int code) => code % 4 == 0 ? null : code;

            public static string S(int code) => Strings[Slot(code)];

            public static Box B(int code) => Boxes[Slot(code)];

            public static Pair P(int code) => new(code, code % 3);

            // The size of a group, walked by hand so that the lambda that asks for it makes no chain of its own.
            public static int Total<T>(IEnumerable<T> group)
            {
                var total = 0;
                foreach (var _ in group)
                {
                    total++;
                }

                return total;
            }

            public static T[] Items<T>(int[] codes, Func<int, T> make)
            {
                var items = new T[codes.Length];
                for (var i = 0; i < codes.Length; i++)
                {
                    items[i] = make(codes[i]);
                }

                return items;
            }

            public static List<T> Filled<T>(T[] items)
            {
                var list = new List<T>();
                foreach (var item in items)
                {
                    list.Add(item);
                }

                return list;
            }
        }

        public static class Second<T>
        {
            public static T[] Array = [];
            public static List<T> List = new();
            public static Seq<T> Seq = new([]);

            public static void Set(T[] items)
            {
                Array = items;
                List = Mk.Filled(items);
                Seq = new Seq<T>(items);
            }
        }

        public sealed class Eq<T> : IEqualityComparer<T>
        {
            private readonly Func<T, int> code;

            public Eq(Func<T, int> code) => this.code = code;

            public bool Equals(T? x, T? y)
            {
                var left = code(x!);
                var right = code(y!);
                Log.Add('=', unchecked(left * 397 + right));
                return left % 4 == right % 4;
            }

            public int GetHashCode(T value)
            {
                var own = code(value);
                Log.Add('h', own);
                return own % 4;
            }
        }

        public sealed class Seq<T> : IEnumerable<T>
        {
            private readonly T[] items;

            public Seq(T[] items) => this.items = items;

            public IEnumerator<T> GetEnumerator()
            {
                Log.Add('G', items.Length);
                return new Walk(items);
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private sealed class Walk : IEnumerator<T>
            {
                private readonly T[] items;
                private int at = -1;

                public Walk(T[] items) => this.items = items;

                public T Current
                {
                    get
                    {
                        Log.Add('C', at);
                        return items[at];
                    }
                }

                object? IEnumerator.Current => Current;

                public bool MoveNext()
                {
                    Log.Add('M', at);
                    return ++at < items.Length;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose() => Log.Add('D', at);
            }
        }

        public sealed class Listing<T> : IList<T>
        {
            private readonly T[] items;
            private readonly Seq<T> walk;

            public Listing(T[] items)
            {
                this.items = items;
                walk = new Seq<T>(items);
            }

            public int Count
            {
                get
                {
                    Log.Add('N', items.Length);
                    return items.Length;
                }
            }

            public T this[int index]
            {
                get
                {
                    Log.Add('I', index);
                    return items[index];
                }
                set => throw new NotSupportedException();
            }

            public bool IsReadOnly => true;

            public void CopyTo(T[] array, int arrayIndex)
            {
                Log.Add('O', arrayIndex);
                items.CopyTo(array, arrayIndex);
            }

            public bool Contains(T item)
            {
                Log.Add('H', 0);
                return System.Array.IndexOf(items, item) >= 0;
            }

            public int IndexOf(T item)
            {
                Log.Add('X', 0);
                return System.Array.IndexOf(items, item);
            }

            public IEnumerator<T> GetEnumerator() => walk.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public void Add(T item) => throw new NotSupportedException();

            public void Clear() => throw new NotSupportedException();

            public void Insert(int index, T item) => throw new NotSupportedException();

            public bool Remove(T item) => throw new NotSupportedException();

            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        public static class Show
        {
            public static string Value(object? value) => value switch
            {
                null => "null",
                string text => "'" + text + "'",
                double number => number.ToString("R", CultureInfo.InvariantCulture),
                IEnumerable items => All(items),
                _ => value.ToString()!,
            };

            private static string All(IEnumerable items)
            {
                var text = new StringBuilder(items is Array ? "[" : "{");
                foreach (var item in items)
                {
                    text.Append(Value(item)).Append(',');
                }

                return text.ToString();
            }

            public static string Thrown(Exception error) =>
                error.GetType().FullName + " " + (error as ArgumentException)?.ParamName;
        }

        """;
}
