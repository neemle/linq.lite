using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CovariantArrayTests
{
    [Theory]
    [InlineData("string", "object", "\"a\"", "\"b\"")]
    [InlineData("string", "IEnumerable<char>", "\"ab\"", "\"\"")]
    [InlineData("string", "IComparable", "\"b\"", "\"a\"")]
    [InlineData("string[]", "object[]", "new[] { \"a\" }", "new string[0]")]
    [InlineData("string[]", "IEnumerable<object>", "new[] { \"a\" }", "new string[0]")]
    [InlineData("List<int>", "System.Collections.IEnumerable", "new() { 1 }", "new()")]
    public void AnArrayReadAsAnArrayOfAWiderElementIsInterceptedInEveryTerminal(
        string narrow,
        string wide,
        string first,
        string second) =>
        ContinuedTerminalRun.Intercepted(
            ElementShapePrograms.Covariant(narrow, wide, first, second), ElementShapePrograms.CovariantChains);

    [Fact]
    public void ASetADictionaryOrAComparisonBehindALinkOverAWiderArrayIsIntercepted()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            string[] narrow = { "b", "a", "B", "c" };
            object[] viewed = narrow;
            var other = new List<object> { "a", "B", "c" };
            Set(narrow.Where<object>(x => !x.Equals("z")).ToHashSet());
            Set(viewed.Select(x => x).ToHashSet());
            Map(narrow.Skip<object>(1).ToDictionary(x => x));
            Map(viewed.Take(3).ToDictionary(x => (string)x, x => x.GetType().Name));
            Console.WriteLine(narrow.Skip<object>(1).SequenceEqual(other));
            Console.WriteLine(viewed.Where(x => !x.Equals("b")).SequenceEqual(other));
            Console.WriteLine(viewed.Take(2).SequenceEqual(other));
            Console.WriteLine(narrow.Select<object, object>(x => x).SequenceEqual(other));

            static void Set<T>(HashSet<T> set) => Console.WriteLine(
                set.GetType() + " " + string.Join(",", set) + " " + set.Comparer.GetType().Name);

            static void Map<TKey, TValue>(Dictionary<TKey, TValue> map) where TKey : notnull => Console.WriteLine(
                map.GetType() + " " + string.Join(",", map) + " " + map.Comparer.GetType().Name);
            """;

        ContinuedTerminalRun.Intercepted(
            source, "Where.ToHashSet", "Select.ToHashSet", "Skip.ToDictionary", "Take.ToDictionary",
            "Skip.SequenceEqual", "Where.SequenceEqual", "Take.SequenceEqual", "Select.SequenceEqual");
    }

    [Fact]
    public void AGenericArrayReadAsItsBaseOrAsAnotherTypeParameterIsIntercepted()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Run.Based(new[] { new Derived { V = 1 }, new Derived { V = 2 } });
            Run.Wider<object, string>(new[] { "a", "bb" }, x => x is "bb");
            Run.Wider<Base, Derived>(new[] { new Derived { V = 3 } }, x => x.V > 2);

            static class Run
            {
                public static void Based<T>(T[] a) where T : Base
                {
                    Console.WriteLine(a.Where<Base>(x => x.V > 1).Count());
                    Console.WriteLine(a.Select<Base, int>(x => x.V).Sum());
                    Console.WriteLine(a.Skip<Base>(1).ToArray().GetType());
                }

                public static void Wider<T, TNarrow>(TNarrow[] a, Func<T, bool> keep) where TNarrow : class, T
                {
                    Console.WriteLine(a.Where<T>(keep).ToArray().GetType());
                    Console.WriteLine(a.Where<T>(keep).ToList().Count);
                    Console.WriteLine(a.Select<T, (T, int)>(x => (x, 1)).Last());
                }
            }

            class Base
            {
                public int V { get; init; }
            }

            sealed class Derived : Base;
            """;

        ContinuedTerminalRun.Intercepted(
            source, "Where.Count", "Select.Sum", "Skip.ToArray", "Where.ToArray", "Where.ToList", "Select.Last");
    }
}
