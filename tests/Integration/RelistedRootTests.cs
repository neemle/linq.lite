using Xunit;

namespace LinqLite.Integration.Tests;

// A framework collection whose object may be a subclass that is an IList<T>: a Skip of nothing walks that list by its
// interface, which declares no nested enumerator, whatever the element type.
public sealed class RelistedRootTests
{
    private const string Methods = """
        static class Walks_NAME_
        {
            public static void Run(_ROOT_<_ELEMENT_> a, int skip)
            {
                Console.WriteLine(a.Select(x => x).Skip(skip).All(x => Seen(x)));
                Console.WriteLine(a.Select(x => x).Skip(skip).Count(x => Seen(x)));
                Console.WriteLine(a.Where(x => Seen(x)).Skip(skip).ToArray().Length);
            }

            public static void Open<T>(_ROOT_<T> a, int skip)
            {
                Console.WriteLine(a.Select(x => x).Skip(skip).Any(x => Seen(x)));
                Console.WriteLine(a.Select(x => x).Skip(skip).ToList().Count);
            }

            private static bool Seen<T>(T value)
            {
                Console.Write(value + ";");
                return true;
            }
        }
        """;

    private const string Listing = """
        class Listing_NAME_(params _ELEMENT_[] values) : _ROOT_<_ELEMENT_>(values), IList<_ELEMENT_>
        {
            private readonly List<_ELEMENT_> list = [.. values, .. values];

            int ICollection<_ELEMENT_>.Count => list.Count;

            bool ICollection<_ELEMENT_>.IsReadOnly => false;

            public _ELEMENT_ this[int index] { get => list[index]; set => list[index] = value; }

            public int IndexOf(_ELEMENT_ item) => list.IndexOf(item);

            public void Insert(int index, _ELEMENT_ item) => list.Insert(index, item);

            public void RemoveAt(int index) => list.RemoveAt(index);

            void ICollection<_ELEMENT_>.Add(_ELEMENT_ item) => list.Add(item);

            void ICollection<_ELEMENT_>.Clear() => list.Clear();

            bool ICollection<_ELEMENT_>.Contains(_ELEMENT_ item) => list.Contains(item);

            void ICollection<_ELEMENT_>.CopyTo(_ELEMENT_[] array, int index) => list.CopyTo(array, index);

            bool ICollection<_ELEMENT_>.Remove(_ELEMENT_ item) => list.Remove(item);

            IEnumerator<_ELEMENT_> IEnumerable<_ELEMENT_>.GetEnumerator()
            {
                Console.Write("listed<");
                foreach (var value in list) yield return value;
                Console.Write(">");
            }
        }
        """;

    [Theory]
    [InlineData("LinkedList")]
    [InlineData("HashSet")]
    [InlineData("Queue")]
    [InlineData("Stack")]
    [InlineData("SortedSet")]
    public void ASkipOfNothingOverAListedSubclassCompilesAndWalksIt(string root)
    {
        (string Name, string Element, string Values)[] elements =
        [
            ("Number", "int", "1, 2, 3"),
            ("Missing", "int?", "1, null, 3"),
            ("Pair", "(int Key, string Text)", "(1, \"a\"), (2, \"b\")"),
        ];
        var calls = string.Concat(
            from element in elements
            from made in new[]
            {
                "new " + root + "<" + element.Element + ">(new " + element.Element + "[] { " + element.Values + " })",
                "new Listing" + element.Name + "(" + element.Values + ")",
            }
            from skip in new[] { 0, 1 }
            select "Walks" + element.Name + ".Run(" + made + ", " + skip + ");\n"
                + "Walks" + element.Name + ".Open(" + made + ", " + skip + ");\n");
        var declared = string.Concat(elements.Select(element => (Methods + "\n" + Listing + "\n")
            .Replace("_NAME_", element.Name, StringComparison.Ordinal)
            .Replace("_ROOT_", root, StringComparison.Ordinal)
            .Replace("_ELEMENT_", element.Element, StringComparison.Ordinal)));

        Parity.Intercepted("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + calls + "\n" + declared);
    }
}
