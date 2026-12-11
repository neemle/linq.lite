using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericContainerTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    public static TheoryData<string, string, int> Cases => new()
    {
        {
            "method of a generic type",
            """
            Console.WriteLine(new C<int>().M(new[] { 1, 2, 3 }, x => x * 2));
            Console.WriteLine(new C<string>().M(new[] { "a", "bb" }, x => x.Length));
            Console.WriteLine(new C<int>().N(new[] { 1, 2, 3 }, x => x > 1));
            Console.WriteLine(string.Join(",", new C<string>().L(new List<string> { "a", "bb" }, x => x + "!")));

            class C<T>
            {
                public int M(T[] a, Func<T, int> f) => a.Select(f).Sum();

                public int N(T[] a, Func<T, bool> p) => a.Where(p).Count();

                public List<T> L(List<T> a, Func<T, T> f) => a.Where(x => f(x) is not null).Select(f).ToList();
            }
            """,
            7
        },
        {
            "generic method of a generic type",
            """
            Console.WriteLine(new C<int>().M(new[] { 1, 2, 3 }, x => x.ToString()));
            Console.WriteLine(new C<string>().M(new List<string> { "a", "bb" }, x => x.Length));

            class C<T>
            {
                public int M<U>(T[] a, Func<T, U> f) => a.Select(f).Count();

                public int M<U>(List<T> a, Func<T, U> f) => a.Select(f).Count();
            }
            """,
            4
        },
        {
            "static method of a nested generic type",
            """
            Console.WriteLine(Outer<int>.Inner.M(new[] { 1, 2, 3 }, x => x * 2));
            Console.WriteLine(Outer<string>.Inner.M(new[] { "a", "bb" }, x => x.Length));

            static class Outer<T>
            {
                public static class Inner
                {
                    public static int M(T[] a, Func<T, int> f) => a.Select(f).Sum();
                }
            }
            """,
            2
        },
        {
            "generic type over a pair",
            """
            var pairs = new List<KeyValuePair<int, string>> { new(1, "a"), new(2, "bb") };
            Console.WriteLine(new P<int, string>().M(pairs, kv => kv.Value.Length));
            Console.WriteLine(string.Join(",", new P<int, string>().Keys(pairs)));

            class P<K, V>
            {
                public int M(List<KeyValuePair<K, V>> a, Func<KeyValuePair<K, V>, int> f) => a.Select(f).Sum();

                public List<K> Keys(List<KeyValuePair<K, V>> a) => a.Select(kv => kv.Key).ToList();
            }
            """,
            4
        },
        {
            "generic local function",
            """
            static int Local<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();
            var extra = 3;
            int Capturing<T>(T[] a) => a.Where(x => x is not null).Select(x => x!.ToString()!.Length + extra).Sum();
            Console.WriteLine(Local(new[] { 1, 2, 3 }, x => x * 2));
            Console.WriteLine(Local(new[] { "a", "bb" }, x => x.Length));
            Console.WriteLine(Capturing(new[] { 10, 200 }));
            Console.WriteLine(Capturing(new[] { "x", "yy", "zzz" }));
            """,
            5
        },
        {
            "generic local function in a method of a generic type",
            """
            Console.WriteLine(new C<int>().M(new[] { 1, 2, 3 }));

            class C<T>
            {
                public int M(T[] a)
                {
                    int Inner<U>(U[] b, Func<U, int> f) => b.Select(f).Sum() + a.Where(x => x is not null).Count();
                    return Inner(new[] { 1, 2 }, x => x) + Inner(new[] { "a" }, x => x.Length);
                }
            }
            """,
            4
        },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainInAGenericContainerIsInterceptedAndPrintsWhatSystemLinqPrints(
        string name,
        string program,
        int interceptors)
    {
        var source = Header + program;

        var run = Harness.Report(source);
        var classic = Harness.Classic(source);

        Assert.True(name.Length > 0);
        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(classic.Failure);
        Parity.AssertSame(classic, run.Result);
        Assert.Equal(interceptors, Parity.InterceptorCount(run.Result));
        Assert.All(ReportReader.Chains(run.Report), chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
    }
}
