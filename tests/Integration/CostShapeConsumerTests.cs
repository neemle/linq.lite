using Xunit;

namespace LinqLite.Integration.Tests;

// The cheaper stores, copies and counters at generic sites: the generated code compiles with no warning in a consumer
// and answers as System.Linq, for value, reference, nullable and covariant elements (LINQ-525, LINQ-558 to LINQ-560).
public sealed class CostShapeConsumerTests
{
    private const string Retyped = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] numbers = { 3, -2, 5, 8, 1 };
        string[] words = { "a", "bbb", "cc" };
        List<int> list = new(numbers);
        List<string> names = new(words);
        Func<object, int> any = x => x is string ? 1 : 0;

        Row(() => G.Added(numbers, x => x * 2, 7));
        Row(() => G.Added(words, x => x.Length, 7));
        Row(() => G.Added<string>(words, any, 7));
        Row(() => G.Added<int>(numbers, null!, 7));
        Row(() => G.Added<int>(null!, x => x, 7));
        Row(() => G.Filtered(numbers, x => x * 2, 7));
        Row(() => G.Filtered(words, x => x.Length, 7));
        Row(() => G.Most(list, x => x > 3 ? x : (int?)null, null));
        Row(() => G.Most(names, x => x.Length, 2));
        Row(() => G.Most(new List<string>(), x => x.Length, null));
        Row(() => G.Least(numbers, x => x * 2, 1));
        Row(() => G.Least(words, x => x.Length, 9));
        Row(() => G.Total(numbers, x => (long)x, new long[] { 1, 2 }));
        Row(() => G.Total(words, x => (long)x.Length, new long[0]));

        static void Row(Func<object?> run)
        {
            try
            {
                Console.WriteLine(run() ?? "null");
            }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
            }
        }

        static class G
        {
            public static int Added<T>(T[] source, Func<T, int> selector, int item) =>
                source.Select(selector).Append(item).Prepend(item).Sum();

            public static int Filtered<T>(T[] source, Func<T, int> selector, int item) =>
                source.Select(selector).Where(x => x > 1).Append(item).Sum();

            public static int? Most<T>(List<T> source, Func<T, int?> selector, int? item) =>
                source.Select(selector).Append(item).Max();

            public static int Least<T>(T[] source, Func<T, int> selector, int item) =>
                source.Where(x => x is not null).Select(selector).Prepend(item).Min();

            public static long Total<T>(T[] source, Func<T, long> selector, long[] more) =>
                source.Where(x => x is not null).Select(selector).Concat(more).Sum();
        }
        """;

    private const string Copied = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        int[] numbers = { 3, -2, 5, 8, 1 };
        string[] words = { "a", "bbb", "cc" };
        object[] covariant = new string[] { "x", "y", "z" };
        (int, string)[] pairs = { (1, "a"), (2, "b") };
        List<int> list = new(numbers);
        List<string> names = new(words);

        foreach (var skip in new[] { 0, 1, 3, 5, 9 })
        {
            Row(() => G.Shifted(numbers, skip, 7));
            Row(() => G.Shifted(words, skip, "z"));
            Row(() => G.Shifted<object>(covariant, skip, "w"));
            Row(() => G.Shifted(pairs, skip, (3, "c")));
            Row(() => G.Joined(list, skip, numbers));
            Row(() => G.Joined(names, skip, words));
            Row(() => G.Framed(names, skip, "first", "last"));
            Row(() => G.Framed(list, skip, -7, -8));
            Row(() => G.Listed(numbers, skip, 7));
            Row(() => G.Listed(names, skip, "z"));
        }

        Row(() => G.Tailed(numbers, x => x > 0, -1, -2));
        Row(() => G.Tailed(words, x => x.Length > 1, "y", "z"));
        Row(() => G.Tailed(new string[0], x => x.Length > 1, "y", "z"));
        Row(() => G.Counted(numbers, x => x > 0));
        Row(() => G.Counted(words, x => x.Length > 5));
        Row(() => G.Ended(list, x => x > 0));
        Row(() => G.Ended(names, x => x.Length > 5));
        foreach (var at in new[] { int.MinValue, -1, 0, 2, 5 })
        {
            Row(() => G.At(list, x => x + 1, at));
            Row(() => G.At(names, x => x + "!", at));
            Row(() => G.Held(numbers, x => x + 1, at));
        }

        Row(() => G.Final(numbers, x => x.ToString()));
        Row(() => G.Final(words, x => x.Length));
        Row(() => G.Final(new string[0], x => x.Length));
        Row(() => G.Mapped(numbers, 9, x => x * 2));
        Row(() => G.Mapped(words, "dddd", x => x.Length));

        static void Row(Func<object?> run)
        {
            try
            {
                Console.WriteLine(Text(run()));
            }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
            }
        }

        static string Text(object? value)
        {
            if (value is null)
            {
                return "null";
            }

            if (value is string || value is not IEnumerable)
            {
                return value.ToString() ?? "null";
            }

            var text = new StringBuilder();
            foreach (var one in (IEnumerable)value)
            {
                text.Append(one).Append(',');
            }

            return text.ToString();
        }

        static class G
        {
            public static T[] Shifted<T>(T[] source, int skip, T item) => source.Skip(skip).Append(item).ToArray();

            public static List<T> Joined<T>(List<T> source, int skip, T[] more) =>
                source.Skip(skip).Take(2).Concat(more).ToList();

            public static T[] Framed<T>(List<T> source, int take, T first, T last) =>
                source.Take(take).Prepend(first).Append(last).ToArray();

            public static List<T> Listed<T>(IEnumerable<T> source, int skip, T item) => source switch
            {
                T[] array => array.Skip(skip).Prepend(item).Append(item).ToList(),
                List<T> held => held.Skip(skip).Concat(held).Concat(held).ToList(),
                _ => new List<T>(),
            };

            public static T[] Tailed<T>(T[] source, Func<T, bool> kept, T one, T two) =>
                source.Where(kept).Append(one).Append(two).ToArray();

            public static int Counted<T>(T[] source, Func<T, bool> kept) => source.Where(kept).Take(2).Count();

            public static T? Ended<T>(List<T> source, Func<T, bool> kept) =>
                source.Where(kept).Skip(1).Take(2).LastOrDefault();

            public static TResult? At<T, TResult>(List<T> source, Func<T, TResult> selector, int index) =>
                source.Select(selector).ElementAtOrDefault(index);

            public static TResult? Held<T, TResult>(T[] source, Func<T, TResult> selector, int index) =>
                source.Select(selector).ElementAtOrDefault(index);

            public static TResult Final<T, TResult>(T[] source, Func<T, TResult> selector) =>
                source.Select(selector).Last();

            public static TResult[] Mapped<T, TResult>(T[] source, T item, Func<T, TResult> selector) =>
                source.Append(item).Select(selector).ToArray();
        }
        """;

    [Fact]
    public void ARetypedDelegateItemAndOperandAtAGenericSiteCompileAndAnswerAsSystemLinq() =>
        Parity.Intercepted(Retyped, left:
        [
            "Select.Append.Max TerminalNotEmitted", "Select.Append.Prepend.Sum LinkOutsideUnitTable",
            "Where.Select.Concat.Sum LinkOutsideUnitTable",
        ]);

    [Fact]
    public void TheCopiesCountersAndReadsAtAGenericSiteCompileAndAnswerAsSystemLinq() =>
        Parity.Intercepted(Copied, left:
        [
            "Append.Select.ToArray LinkOutsideUnitTable", "Skip.Append.ToArray LinkOutsideUnitTable",
            "Skip.Concat.Concat.ToList LinkOutsideUnitTable", "Skip.Prepend.Append.ToList LinkOutsideUnitTable",
            "Skip.Take.Concat.ToList LinkOutsideUnitTable", "Take.Prepend.Append.ToArray LinkOutsideUnitTable",
            "Where.Append.Append.ToArray LinkOutsideUnitTable",
        ]);
}
