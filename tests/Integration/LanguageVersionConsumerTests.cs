using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// A consumer before C# 14 or 11 builds the two shapes that broke its build and answers as System.Linq: a mapped
// list or array of an interface-typed source (LINQ-650) and Min and Max of a nullable number (LINQ-651).
public sealed class LanguageVersionConsumerTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal sealed class Item
        {
            public int Id;
            public int? Stock;
            public long? Huge;
            public float? Weight;
            public double? Score;
            public decimal? Price;
        }

        internal static class Program
        {
            private static void Main()
            {
                foreach (var length in new[] { 0, 1, 4 })
                {
                    var items = new Item[length];
                    var none = new Item[length];
                    for (var i = 0; i < length; i++)
                    {
                        none[i] = new Item { Id = i };
                        items[i] = i == 1 ? new Item { Id = i } : new Item
                        {
                            Id = i, Stock = 7 - i, Huge = i * 3, Weight = i == 2 ? float.NaN : i,
                            Score = -i, Price = i + 0.5m,
                        };
                    }

                    Run(items);
                    Run(none);
                }

                Run(null);
            }

            private static void Run(Item[] array)
            {
                var list = array == null ? null : new List<Item>(array);
                Show(() => Lines(ReadOnly(array)) + Lines(ReadOnly(list)));
                Show(() => Lines(Listed(array)) + Lines(Listed(list)));
                Show(() => Lines(Collected(array)) + Lines(Collected(list)));
                Show(() => Lines(Counted(array)) + Lines(Counted(list)));
                Show(() => list.Max(x => x.Stock));
                Show(() => array.Min(x => x.Stock));
                Show(() => list.Max(x => x.Huge));
                Show(() => array.Min(x => x.Huge));
                Show(() => list.Max(x => x.Weight));
                Show(() => array.Min(x => x.Weight));
                Show(() => list.Max(x => x.Score));
                Show(() => array.Min(x => x.Score));
                Show(() => list.Max(x => x.Price));
                Show(() => array.Min(x => x.Price));
                Show(() => list.Select(x => x.Stock).Max());
                Show(() => array.Select(x => x.Huge).Min());
                Show(() => list.Select(x => x.Weight).Min());
                Show(() => array.Select(x => x.Score).Max());
                Show(() => list.Select(x => x.Price).Min());
                Show(() => list.Where(x => x.Id > 0).Min(x => x.Stock));
                Show(() => array.Where(x => x.Id > 0).Max(x => x.Price));
                Show(() => array.Max(x => x.Id > 1 ? (int?)x.Id : null));
            }

            private static IEnumerable<int> ReadOnly(IReadOnlyList<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Listed(IList<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Collected(ICollection<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static IEnumerable<int> Counted(IReadOnlyCollection<Item> a) =>
                a.Select(x => Seen(x.Id)).ToList().Concat(a.Select(x => Seen(x.Id + 1)).ToArray());

            private static string Lines(IEnumerable<int> values) => string.Join(",", values) + ";";

            private static int Seen(int x)
            {
                Console.Write("s" + x + " ");
                return x;
            }

            private static void Show<T>(Func<T> call)
            {
                try
                {
                    var value = call();
                    Console.WriteLine(value == null ? "null" : value.ToString());
                }
                catch (ArgumentNullException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                catch (InvalidOperationException e) { Console.WriteLine(e.GetType().Name); }
            }
        }
        """;

    private static readonly string Intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";

    // The 18 extremes are intercepted at every version; the 8 mapped lists and arrays from C# 11 on, before which
    // they stay on System.Linq.
    [Theory]
    [InlineData("7.3", 18)]
    [InlineData("8", 18)]
    [InlineData("9", 18)]
    [InlineData("10", 18)]
    [InlineData("11", 26)]
    [InlineData("12", 26)]
    [InlineData("13", 26)]
    [InlineData("14", 26)]
    public void TheChainsBuildAndAnswerAsSystemLinq(string version, int intercepted)
    {
        var result = OffAndOn.Run(
            Program, "-p:LangVersion=" + version, "-p:ImplicitUsings=disable", "-p:Nullable=disable");

        Assert.InRange(OffAndOn.Lines(result, Intercepted), intercepted, int.MaxValue);
    }
}
