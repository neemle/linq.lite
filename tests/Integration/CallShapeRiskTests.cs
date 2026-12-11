using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CallShapeRiskTests
{
    [Fact]
    public void RootPassedByReferenceIsInterceptedAndGivesWhatSystemLinqGives()
    {
        var source = CallShapePrograms.Header + """
            int[] a = { 1, 2, 3, 4, 5 };
            List<int> l = new() { 1, 2, 3, 4, 5 };
            Console.WriteLine(Holder.ByRef(ref a) + Holder.ByIn(in a));
            Console.WriteLine(Holder.ListByRef(ref l) + Holder.ListByIn(in l));

            static class Holder
            {
                public static int ByRef(ref int[] a) => a.Where(x => x > 1).Select(x => x * 3).Sum();

                public static int ByIn(in int[] a) => a.Where(x => x > 1).Select(x => x * 3).Count();

                public static int ListByRef(ref List<int> a) => a.Where(x => x > 1).Select(x => x * 3).Sum();

                public static int ListByIn(in List<int> a) => a.Where(x => x > 1).Select(x => x * 3).Count();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(12, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ChainInAMethodThatHoldsARefStructLocalIsInterceptedWithStaticLambdas()
    {
        var source = CallShapePrograms.Header + """
            Console.WriteLine(Holder.Run(new[] { 1, 2, 3, 4, 5 }));
            Console.WriteLine(Holder.RunList(new List<int> { 1, 2, 3, 4, 5 }));

            static class Holder
            {
                public static int Run(int[] a)
                {
                    Span<int> window = stackalloc int[2];
                    window[0] = a.Length;
                    return window[0] + a.Where(static x => x > 1).Select(static x => x * 3).Count();
                }

                public static int RunList(List<int> a)
                {
                    ReadOnlySpan<int> window = [1, 2];
                    return window.Length + a.Where(static x => x > 1).Select(static x => x * 3).Sum();
                }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(6, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("string[] a = { \"x\", \"yy\", \"zzz\" };")]
    [InlineData("List<string> a = new() { \"x\", \"yy\", \"zzz\" };")]
    public void GenericMethodGroupAndContravariantDelegateVariableAreIntercepted(string declaration)
    {
        var source = CallShapePrograms.Header + declaration + """

            Func<object, bool> longer = o => T.Probe(o);
            Console.WriteLine(a.Where(T.Is<string>).Select(T.Len).Count());
            Console.WriteLine(a.Where<string>(longer).Select(s => s.Length).Sum());

            static class T
            {
                public static bool Is<TItem>(TItem item) => item is not null;

                public static bool Probe(object o)
                {
                    Console.WriteLine("probe " + o);
                    return o.ToString()!.Length > 1;
                }

                public static int Len(string s) => s.Length;
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(6, Parity.InterceptorCount(result));
    }

    [Fact]
    public void DelegateReturnedByACallAndEvaluatedOncePerLinkIsInterceptedOnBothRoots()
    {
        var source = CallShapePrograms.Header + """
            int[] a = { 1, 2, 3, 4, 5 };
            List<int> l = new() { 1, 2, 3, 4, 5 };
            Console.WriteLine(a.Where(Make("p")).Select(Map("f")).Sum());
            Console.WriteLine(l.Where(Make("p")).Select(Map("f")).Sum());

            static Func<int, bool> Make(string name)
            {
                Console.WriteLine("make " + name);
                return x => x % 2 == 1;
            }

            static Func<int, int> Map(string name)
            {
                Console.WriteLine("map " + name);
                return x => x * 3;
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(6, Parity.InterceptorCount(result));
    }
}
