using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToListTests
{
    private const string AllocationProgram = """
        using System;
        using System.Linq;

        int[] a = new int[100];
        for (var i = 0; i < a.Length; i++) a[i] = i;
        for (var i = 0; i < 50; i++) Chain(a);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++) Chain(a);
        Console.WriteLine((GC.GetAllocatedBytesForCurrentThread() - before) / 200);

        static int Chain(int[] items)
        {
            var list = items.Where(x => x % 2 == 1).Select(x => x * 3).ToList();
            return list.Count;
        }
        """;

    public static TheoryData<string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, int>();
            foreach (var name in ToListPrograms.Names)
            {
                foreach (var length in ToListPrograms.Lengths)
                {
                    data.Add(name, length);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void InterceptedToListPrintsWhatSystemLinqPrints(string name, int length)
    {
        var result = Parity.Intercepted(ToListPrograms.Source(name, length));

        Assert.Null(result.Failure);
        Assert.NotEmpty(result.Output);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void GeneratedSourceHasOneInterceptorPerLink(string name, int length)
    {
        var result = Parity.Intercepted(ToListPrograms.Source(name, length));

        Assert.Single(result.GeneratedSources);
        Assert.Equal(ToListPrograms.Links(name), Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("a.Where(x => T.P(x)).Select(x => T.F(x)).ToList()")]
    [InlineData("a.Select(x => T.F(x)).ToList()")]
    public void ThrowingLambdaFailsTheSameWayAndAfterTheSameCalls(string chain)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(5),
            "var l = " + chain.Replace("T.F(x)", "T.Boom(x)") + "; " + ToListPrograms.Print("l")).Replace(
            "public static int F(int x)",
            "public static int Boom(int x) { Console.WriteLine(\"b\" + x); if (x == 3) throw new "
                + "InvalidOperationException(\"boom\"); return x; }\n    public static int F(int x)");

        var result = Parity.Intercepted(source);

        Assert.Equal("System.InvalidOperationException", result.Failure?.Type);
    }

    [Fact]
    public void SelectorThatRunsAnotherToListChainIsReentrant()
    {
        var statement =
            "var l = a.Where(x => T.P(x)).Select(x => { var inner = a.Where(y => y <= x).Select(y => y * 2).ToList(); "
                + "return inner.Count; }).ToList(); " + ToListPrograms.Print("l");

        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(5), statement));

        Assert.Null(result.Failure);
        Assert.Equal(6, Parity.InterceptorCount(result));
    }

    [Fact]
    public void BytesAllocatedPerCallWithTheGeneratorOnAreNotAboveTheBytesWithItOff()
    {
        var source = AllocationProgram;

        var off = long.Parse(Harness.Classic(source).Output.Trim());
        var generated = Harness.Run(source);
        var on = long.Parse(generated.Output.Trim());

        TestContext.Current.TestOutputHelper?.WriteLine(
            "a.Where(p).Select(f).ToList() over 100 elements, bytes per call: generator off " + off + ", generator on "
                + on);
        Assert.NotEmpty(generated.GeneratedSources);
        Assert.True(off > 0, "the measurement sees the result list");
        Assert.True(on <= off, "generator on allocates " + on + " bytes per call, generator off " + off);
    }

    [Fact]
    public void ToListDirectlyOnTheArrayStaysOnSystemLinqWithNoGeneratedSource()
    {
        var result = Parity.Untouched(ChainPrograms.Wrap(ChainPrograms.Array(5),
            "var l = a.ToList(); " + ToListPrograms.Print("l")));

        Assert.Null(result.Failure);
        Assert.Empty(result.GeneratedSources);
        Assert.Equal("5 5 1,2,3,4,5", result.Output.Trim());
    }

    [Fact]
    public void ContinuedListIsInterceptedAndTheContinuationReadsTheList()
    {
        const string statement = "Console.WriteLine(a.Where(x => T.P(x)).ToList().Count);";

        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(5), statement));

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
    }
}
