using Xunit;

namespace LinqLite.Integration.Tests;

// A join over a List<T> of a derived element: Count and ToList give what System.Linq gives.
public sealed class ConcatViewTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        object[] boxes = { 1, "x" };
        var objects = new List<object> { 2 };
        var words = new List<string> { "a", "bb" };
        var none = new List<string>();
        List<string> derived = new Derived { "d" };
        List<string> own = new Own { "o" };
        string[] array = { "v", "w" };
        List<string> missing = null!;

        T.Show(() => boxes.Concat(words).Count());
        T.Show(() => boxes.Concat(words).ToList());
        T.Show(() => objects.Concat(words).Count());
        T.Show(() => objects.Concat(words).ToList());
        T.Show(() => words.Concat<object>(boxes).Count());
        T.Show(() => words.Concat<object>(boxes).ToList());
        T.Show(() => words.Concat<object>(words).Count());
        T.Show(() => words.Concat<object>(words).ToList());
        T.Show(() => array.Concat<object>(words).ToList());
        T.Show(() => objects.Concat(none).ToList());
        T.Show(() => none.Concat<object>(none).ToList());
        T.Show(() => none.Concat<object>(none).Count());
        T.Show(() => objects.Concat(derived).ToList());
        T.Show(() => objects.Concat(own).ToList());
        T.Show(() => own.Concat<object>(objects).ToList());
        T.Show(() => objects.Concat(own).Count());
        T.Show(() => objects.Concat(missing).Count());
        T.Show(() => missing.Concat<object>(objects).Count());
        T.Show(() => boxes.Concat(missing).ToList());

        static class T
        {
            public static void Show(Func<object> call)
            {
                try
                {
                    var value = call();
                    Console.WriteLine(value is List<object> list
                        ? list.Capacity + "[" + string.Join(";", list) + "]"
                        : value);
                }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            }
        }

        class Derived : List<string>;

        class Own : List<string>, IEnumerable<string>
        {
            IEnumerator<string> IEnumerable<string>.GetEnumerator()
            {
                yield return "own";
                yield return "owner";
            }
        }
        """;

    private const string Items = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        object box = 1;
        var words = new List<string> { "a", "bb" };
        var none = new List<string>();
        List<string> derived = new Derived { "d" };
        List<string> own = new Own { "o" };
        List<string> missing = null!;

        T.Show(() => words.Append(box).Count());
        T.Show(() => words.Append(box).ToList());
        T.Show(() => words.Prepend(box).Count());
        T.Show(() => words.Prepend(box).ToList());
        T.Show(() => none.Append<object>(null!).ToList());
        T.Show(() => none.Prepend(box).ToList());
        T.Show(() => derived.Append(box).ToList());
        T.Show(() => own.Append(box).Count());
        T.Show(() => own.Prepend(box).ToList());
        T.Show(() => missing.Append(box).Count());
        T.Show(() => missing.Prepend(box).ToList());

        static class T
        {
            public static void Show(Func<object> call)
            {
                try
                {
                    var value = call();
                    Console.WriteLine(value is List<object> list
                        ? list.Capacity + "[" + string.Join(";", list) + "]"
                        : value);
                }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            }
        }

        class Derived : List<string>;

        class Own : List<string>, IEnumerable<string>
        {
            IEnumerator<string> IEnumerable<string>.GetEnumerator()
            {
                yield return "own";
                yield return "owner";
            }
        }
        """;

    [Fact]
    public void AnItemBesideAListOfADerivedElementIsCountedAndListedAsSystemLinqDoes() =>
        ContinuedTerminalRun.Intercepted(
            Items,
            [
                "Append.Count", "Append.ToList", "Prepend.Count", "Prepend.ToList", "Append.ToList", "Prepend.ToList",
                "Append.ToList", "Append.Count", "Prepend.ToList", "Append.Count", "Prepend.ToList",
            ]);

    [Fact]
    public void AListOfADerivedElementIsJoinedAsSystemLinqJoinsIt() => ContinuedTerminalRun.Intercepted(
        Program,
        [
            "Concat.Count", "Concat.ToList", "Concat.Count", "Concat.ToList", "Concat.Count", "Concat.ToList",
            "Concat.Count", "Concat.ToList", "Concat.ToList", "Concat.ToList", "Concat.ToList", "Concat.Count",
            "Concat.ToList", "Concat.ToList", "Concat.ToList", "Concat.Count", "Concat.Count", "Concat.Count",
            "Concat.ToList",
        ]);
}
