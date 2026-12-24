using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The spike of LINQ-414: a query becomes the fused code when the tokens of its calls name the generated methods.
public sealed class QueryRewriteSpikeTests
{
    private const string Source = """
        using System;
        using System.Linq;

        public static class Site
        {
            public static int Seen;

            public static int Query(int[] a) => (from x in a where Kept(x) select x).Count();

            public static int Twin(int[] a) => a.Where(x => Kept(x)).Count();

            private static bool Kept(int x)
            {
                Seen = unchecked((Seen * 31) + x);
                return x == 13 ? throw new InvalidOperationException("thirteen") : x > 1;
            }

            public static void Main()
            {
            }
        }
        """;

    [Fact]
    public void TheCallsOfAQueryTakeTheTokensOfTheGeneratedMethodsAndNothingElseOfTheImageChanges()
    {
        var image = Emitted();

        var patched = Patched(image);

        Assert.Equal(image.Length, patched.Length);
        Assert.InRange(image.Zip(patched).Count(pair => pair.First != pair.Second), 1, 8);
        Assert.Equal(patched, Patched(Emitted()));
        Assert.DoesNotContain(CallTokens.Of(patched, "Site", "Query"), call => call.Framework);
        Assert.Equal(
            CallTokens.Of(image, "Site", "Query").Select(call => call.Offset),
            CallTokens.Of(patched, "Site", "Query").Select(call => call.Offset));
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 })]
    [InlineData(new int[0])]
    [InlineData(new[] { 5, 13, 7 })]
    [InlineData(null)]
    public void ThePatchedQueryAnswersAndFailsAsTheOneOfSystemLinq(int[]? source)
    {
        var image = Emitted();

        Assert.Equal(Outcome(image, source), Outcome(Patched(image), source));
    }

    [Fact]
    public void ThePatchedQueryAllocatesWhatTheInterceptedChainAllocates()
    {
        var site = Assembly.Load(Patched(Emitted())).GetType("Site")!;
        var query = Called(site, "Query");
        var twin = Called(site, "Twin");
        int[] source = [1, 2, 3, 4];
        for (var warm = 0; warm < 3; warm++)
        {
            Assert.Equal(twin(source), query(source));
        }

        Assert.Equal(0, Allocated(twin, source));
        Assert.Equal(0, Allocated(query, source));
    }

    private static long Allocated(Func<int[], int> call, int[] source)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        call(source);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static string Outcome(byte[] image, int[]? source)
    {
        var site = Assembly.Load(image).GetType("Site")!;
        string text;
        try
        {
            text = Called(site, "Query")(source!).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is ArgumentNullException or InvalidOperationException)
        {
            text = e.GetType() + e.Message;
        }

        return text + " " + site.GetField("Seen")!.GetValue(null);
    }

    private static Func<int[], int> Called(Type site, string method) =>
        site.GetMethod(method)!.CreateDelegate<Func<int[], int>>();

    private static byte[] Patched(byte[] image)
    {
        var query = CallTokens.Of(image, "Site", "Query").Where(call => call.Framework).ToList();
        var generated = CallTokens.Of(image, "Site", "Twin").ToList();
        Assert.Equal(["Where", "Count"], query.Select(call => call.Name));
        Assert.Equal(query.Count, generated.Count);
        Assert.All(query.Zip(generated), pair => Assert.True(
            !pair.Second.Framework && pair.Second.Name.StartsWith(pair.First.Name, StringComparison.Ordinal),
            pair.Second.Name));
        return CallTokens.Replaced(
            image, query.Zip(generated, (from, to) => (from.Offset, to.Token)));
    }

    private static byte[] Emitted()
    {
        var output = Harness.Generate([Source]).Output;
        var deterministic = output.WithOptions(
            ((Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions)output.Options).WithDeterministic(true)
                .WithOptimizationLevel(OptimizationLevel.Release));
        using var image = new MemoryStream();
        using var symbols = new MemoryStream();
        var emitted = deterministic.Emit(
            image, symbols, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));
        return image.ToArray();
    }
}
