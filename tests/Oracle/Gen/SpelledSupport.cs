namespace LinqLite.Oracle;

// What the spelled chains call: helpers of Trace whose witness types a lambda, and the types a chain runs over.
internal static class SpelledSupport
{
    public const string Members = """
            public static T Made<T>(string tag, int x, T answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}({x})"));
                return x == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static T MadeAt<T>(string tag, int x, int i, T answer)
            {
                Calls.Add(FormattableString.Invariant($"{tag}@{i}({x})"));
                return x == selectorThrowsOn ? throw new InvalidOperationException() : answer;
            }

            public static T Seed<T>(T value)
            {
                Calls.Add("seed");
                return value;
            }

            public static T[]? Carried<T>(int[]? source, Func<int, T> make)
            {
                if (source is null)
                {
                    return null;
                }

                var items = new T[source.Length];
                for (var index = 0; index < items.Length; index++)
                {
                    items[index] = make(source[index]);
                }

                return items;
            }

            public static List<T>? Listed<T>(List<int>? source, Func<int, T> make)
            {
                if (source is null)
                {
                    return null;
                }

                var items = new List<T>();
                foreach (var value in source)
                {
                    items.Add(make(value));
                }

                return items;
            }

            public static IEnumerable<TOut> Projected<T, TOut>(IEnumerable<T>? source, bool isNull, Func<T, TOut> make)
            {
                if (isNull)
                {
                    return null!;
                }

                var items = new List<TOut>();
                foreach (var value in source ?? new List<T>())
                {
                    items.Add(make(value));
                }

                return items;
            }

            public static Func<T, bool> Test<T>(IEnumerable<T>? witness, bool isNull, Func<T, bool> lambda) =>
                isNull ? null! : lambda;

            public static Func<T, int, bool> TestAt<T>(
                IEnumerable<T>? witness, bool isNull, Func<T, int, bool> lambda) => isNull ? null! : lambda;

            public static Func<T, TOut> Make<T, TOut>(IEnumerable<T>? witness, bool isNull, Func<T, TOut> lambda) =>
                isNull ? null! : lambda;

            public static Func<T, int, TOut> MakeAt<T, TOut>(
                IEnumerable<T>? witness, bool isNull, Func<T, int, TOut> lambda) => isNull ? null! : lambda;

            public static Func<TAcc, T, TAcc> Step<TAcc, T>(
                TAcc like, IEnumerable<T>? witness, bool isNull, Func<TAcc, T, TAcc> lambda) =>
                isNull ? null! : lambda;

            public static Func<TAcc, TOut> End<TAcc, TOut>(TAcc like, bool isNull, Func<TAcc, TOut> lambda) =>
                isNull ? null! : lambda;

            public static TOut[]? Out<T, TOut>(Func<T, TOut> lambda) => null;

            public static TOut[]? Out<T, TOut>(Func<T, int, TOut> lambda) => null;

            public static T One<T>(IEnumerable<T>? witness) => default!;

            public static string Shown(object? value)
            {
                if (value is null)
                {
                    return "null";
                }

                if (value is bool answer)
                {
                    return Show(answer);
                }

                if (value is Box box)
                {
                    return Show(box);
                }

                if (value is string text)
                {
                    return "\"" + text + "\"";
                }

                if (value is not System.Collections.IEnumerable items)
                {
                    return FormattableString.Invariant($"{value}");
                }

                var shown = new List<string>();
                foreach (var item in items)
                {
                    shown.Add(Shown(item));
                }

                return (items.GetType().IsArray ? "array[" : "[") + string.Join(",", shown) + "]";
            }

            public static string Origin<T>(IEnumerable<T>? source, object? result)
            {
                if (source is null || result is null || result is string || result.GetType().IsValueType)
                {
                    return string.Empty;
                }

                var at = 0;
                foreach (var item in source)
                {
                    if (ReferenceEquals(item, result))
                    {
                        return FormattableString.Invariant($"@{at}");
                    }

                    at++;
                }

                return string.Empty;
            }

            public static Walked? NullWalked() => null;

        """;

    public const string Types = """

        internal sealed class Walked : IEnumerable<int>
        {
            private readonly int[] values;

            public Walked(int[] values)
            {
                this.values = values;
            }

            public IEnumerator<int> GetEnumerator()
            {
                Trace.Equality("GetEnumerator");
                return new Walk(values);
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        internal sealed class Walk : IEnumerator<int>
        {
            private readonly int[] values;

            private int next;

            public Walk(int[] values)
            {
                this.values = values;
            }

            public int Current { get; private set; }

            object System.Collections.IEnumerator.Current => Current;

            public bool MoveNext()
            {
                Trace.Equality("MoveNext");
                if (next >= values.Length)
                {
                    return false;
                }

                Current = values[next++];
                return true;
            }

            public void Reset() => throw new NotSupportedException();

            public void Dispose() => Trace.Equality("Dispose");
        }

        file sealed class FiledClass(int v)
        {
            public int V => v;

            public override string ToString() => FormattableString.Invariant($"filed {v}");
        }

        file readonly struct FiledStruct(int v)
        {
            public int V => v;

            public override string ToString() => FormattableString.Invariant($"filed {v}");
        }

        internal sealed class Carton<T>(int v)
        {
            public int V => v;

            public override string ToString() => FormattableString.Invariant($"carton {v}");
        }

        """;
}
