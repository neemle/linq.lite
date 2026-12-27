using System.Reflection;
using LinqLite.Build;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// The patch step alone (LINQ-509): records in a compiled image give the query calls the tokens of stand-ins.
public sealed class QueryPatchTests
{
    private const string Query = "(from x in a where Kept(x) select Twice(x)).Sum().ToString()";

    private static readonly Dictionary<string, string> Places = new()
    {
        ["method"] = "public static string Run(int[] a) => QUERY;",
        ["lambda"] = "public static string Run(int[] a) { System.Func<string> f = () => QUERY; return f(); }",
        ["local"] = "public static string Run(int[] a) { string F() => QUERY; return F(); }",
        ["iterator"] = """
            public static string Run(int[] a) { foreach (var one in Each(a)) { return one; } return ""; }
            private static System.Collections.Generic.IEnumerable<string> Each(int[] a) { yield return QUERY; }
            """,
        ["async"] = """
            public static string Run(int[] a) => Later(a).GetAwaiter().GetResult();
            private static async System.Threading.Tasks.Task<string> Later(int[] a)
            {
                await System.Threading.Tasks.Task.Yield();
                return QUERY;
            }
            """,
        ["field"] = """
            private static readonly int[] a = { 1, 2, 3 };
            private static readonly string Held = QUERY;
            public static string Run(int[] unused) => Held;
            """,
        ["generic"] = """
            public static string Run(int[] a) => Box<string>.Of(a);
            private static class Box<T> { public static string Of(int[] a) => QUERY; }
            """,
        ["capture"] = """
            public static string Run(int[] a)
            {
                var least = a == null ? 0 : a.Length / 2;
                return (from x in a where x > least select Twice(x + least)).Sum().ToString();
            }
            """,
    };

    public static TheoryData<string, OptimizationLevel> EveryPlace()
    {
        var data = new TheoryData<string, OptimizationLevel>();
        foreach (var place in Places.Keys)
        {
            data.Add(place, OptimizationLevel.Debug);
            data.Add(place, OptimizationLevel.Release);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryPlace))]
    public void TheClauseCallsOfAQueryNameTheStandInsWhereverTheQueryStands(string place, OptimizationLevel level)
    {
        var (image, symbols) = QuerySites.Emit(Program(Places[place]), level);

        var result = CallPatcher.Patch(image, symbols);

        Assert.All(result.Chains, chain => Assert.Null(chain.Reason));
        Assert.Single(result.Chains);
        var taken = CallTokens.All(result.Image).Where(call => call.Name.StartsWith("Taken", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(["Taken0", "Taken1"], taken.Select(call => call.Name).Order());
        OnlyOperandsAndTheGateDiffer(image, result.Image, taken.Select(call => call.Offset));
        foreach (var source in new int[]?[] { [1, 2, 3], [], [5, 13], null })
        {
            Assert.Equal(Outcome(image, source), Outcome(result.Image, source));
        }
    }

    [Fact]
    public void AQueryOfTopLevelStatementsIsPatched()
    {
        const string program = """
            using System.Linq;
            var a = new[] { 1, 2, 3 };
            System.Console.WriteLine((from x in a where x > 1 select x * 2).Sum());
            """;
        var (image, symbols) = QuerySites.Emit(program, kind: OutputKind.ConsoleApplication);

        var result = CallPatcher.Patch(image, symbols);

        Assert.All(result.Chains, chain => Assert.Null(chain.Reason));
        Assert.True(result.Changed);
        Assert.Equal(ProgramRunner.Run(new MemoryStream(image)).Output,
            ProgramRunner.Run(new MemoryStream(result.Image)).Output);
    }

    [Fact]
    public void TheSameInputGivesTheSameBytesAndAPatchedImageIsLeftAsItIs()
    {
        var (image, symbols) = QuerySites.Emit(Program(Places["method"]));

        var first = CallPatcher.Patch(image, symbols);
        var again = CallPatcher.Patch(first.Image, symbols);

        Assert.Equal(first.Image, CallPatcher.Patch(image, symbols).Image);
        Assert.False(again.Changed);
        Assert.Equal(first.Image, again.Image);
        Assert.All(again.Chains, chain => Assert.True(chain.Applied));
    }

    [Fact]
    public void AnEmbeddedPdbServesAsTheOneBesideTheImage()
    {
        var (image, symbols) = QuerySites.Emit(Program(Places["method"]), embedded: true);

        var result = CallPatcher.Patch(image, symbols);

        Assert.True(result.Changed);
        Assert.All(result.Chains, chain => Assert.True(chain.Applied));
    }

    [Theory]
    [InlineData("target", "is not Enumerable.Select")]
    [InlineData("signature", "signature of the call differs")]
    [InlineData("generic", "is generic")]
    [InlineData("instance", "is not static")]
    [InlineData("checksum", "checksum of the record")]
    [InlineData("version", "unknown version")]
    [InlineData("data", "cannot be read")]
    [InlineData("links", "not one per link")]
    [InlineData("missing", "0 methods have a sequence point at 5:1")]
    public void ARecordThatDoesNotMatchLeavesTheWholeChain(string fault, string reason)
    {
        var (image, symbols) = QuerySites.Emit(Program(Places["method"]), change: stands => Break(stands[0], fault));

        var result = CallPatcher.Patch(image, symbols);

        Assert.False(result.Changed);
        Assert.Equal(image, result.Image);
        Assert.Contains(result.Chains, chain => chain.Reason?.Contains(reason, StringComparison.Ordinal) == true);
    }

    [Fact]
    public void AChainWithoutAGateIsLeft()
    {
        var (image, symbols) = QuerySites.Emit(Program(Places["method"]), gated: false);

        var result = CallPatcher.Patch(image, symbols);

        Assert.Equal(image, result.Image);
        Assert.Equal("the chain has 0 gates", Assert.Single(result.Chains).Reason);
    }

    [Fact]
    public void AMethodNamedTwiceByLdftnIsLeft()
    {
        const string program = """
            using System;
            using System.Linq;
            public static class Site
            {
                public static string Run(int[] a)
                {
                    Func<int, bool> first = Kept;
                    Func<int, bool> second = Kept;
                    return (from x in a where x > 1 select x).Count().ToString() + first(1) + second(1);
                }

                private static bool Kept(int x)
                {
                    return x > 1;
                }
            }
            """;
        var line = program.Split('\n').ToList().FindIndex(text => text.Trim() == "return x > 1;") + 1;
        var (image, symbols) = QuerySites.Emit(program, change: stands =>
        {
            stands[0].Data[6] = line.ToString();
            stands[0].Data[7] = "9";
        });

        var result = CallPatcher.Patch(image, symbols);

        Assert.Equal(image, result.Image);
        Assert.Contains("ldftn", Assert.Single(result.Chains).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoMethodsAtOneAnchorAreLeft()
    {
        const string program = """
            using System.Linq;
            #if SECOND
            namespace Second
            #else
            namespace First
            #endif
            {
                public static class Site
                {
                    public static int Run(int[] a) => (from x in a where x > 1 select x).Count();
                }
            }
            """;
        var (image, symbols) = QuerySites.Emit(program, doubled: true);

        var result = CallPatcher.Patch(image, symbols);

        Assert.Equal(image, result.Image);
        Assert.StartsWith("2 methods", Assert.Single(result.Chains).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AGateThatSharesItsBodyWithAnotherMethodLeavesItsChain()
    {
        // An optimised image that is not deterministic holds one body for the gate and for Off (LINQ-601).
        var (image, symbols) = QuerySites.Emit(
            Program(Places["method"] + "\npublic static bool Off() => false;"), deterministic: false);

        var result = CallPatcher.Patch(image, symbols);

        Assert.Equal(image, result.Image);
        Assert.Equal("the gate of the chain shares its body with another method", Assert.Single(result.Chains).Reason);
    }

    [Fact]
    public void WithoutAPdbEveryChainIsLeft()
    {
        var (image, _) = QuerySites.Emit(Program(Places["method"]));

        var result = CallPatcher.Patch(image, null);

        Assert.Equal(image, result.Image);
        Assert.Equal("the image has no portable PDB", Assert.Single(result.Chains).Reason);
    }

    [Fact]
    public void AChainThatIsLeftDoesNotHoldBackAnotherChainOfTheImage()
    {
        var (image, symbols) = QuerySites.Emit(
            Program("""
                public static string Run(int[] a) => QUERY;
                public static int Other(int[] a) => (from x in a where x > 2 select x).Count();
                """),
            change: stands => Break(stands[1], "signature"));

        var result = CallPatcher.Patch(image, symbols);

        Assert.False(result.Chains.Single(chain => chain.Chain == "c0").Applied);
        Assert.True(result.Chains.Single(chain => chain.Chain == "c1").Applied);
        var calls = CallTokens.All(result.Image).Select(call => call.Name)
            .Where(name => name.StartsWith("Taken", StringComparison.Ordinal));
        Assert.Equal(["Taken2"], calls);
    }

    [Fact]
    public void AnImageWithNoRecordIsReturnedUnreadAndUnchanged()
    {
        var (image, _) = QuerySites.Emit(
            "public static class Site { public static int Run(int[] a) => a.Length; }");

        var result = CallPatcher.Patch(image, [1, 2, 3]);

        Assert.Same(image, result.Image);
        Assert.False(result.Changed);
        Assert.Empty(result.Chains);
    }

    private static void Break(StandIn stand, string fault)
    {
        switch (fault)
        {
            case "target":
                stand.Data[3] = "Select";
                break;
            case "signature":
                stand.Returns = "object";
                break;
            case "generic":
                stand.Generic = "<TUnused>";
                break;
            case "instance":
                stand.Instance = true;
                break;
            case "checksum":
                stand.Data[5] = "00";
                break;
            case "version":
                stand.Version = 2;
                break;
            case "data":
                stand.Data[6] = "x";
                break;
            case "links":
                stand.Data[2] = "9";
                break;
            default:
                stand.Data[6] = "5";
                stand.Data[7] = "1";
                break;
        }
    }

    private static string Program(string members) => $$"""
        using System;
        using System.Linq;

        public static class Site
        {
            public static int Seen;

            {{members.Replace("QUERY", Query, StringComparison.Ordinal)}}

            private static bool Kept(int x)
            {
                Seen = unchecked((Seen * 31) + x);
                return x == 13 ? throw new InvalidOperationException("thirteen") : x > 1;
            }

            private static int Twice(int x)
            {
                Seen = unchecked((Seen * 37) + x);
                return x * 2;
            }
        }
        """;

    // The one byte besides the operands is the gate of the chain: ldc.i4.0 becomes ldc.i4.1.
    private static void OnlyOperandsAndTheGateDiffer(byte[] before, byte[] after, IEnumerable<int> operands)
    {
        var allowed = operands.SelectMany(at => Enumerable.Range(at, 4)).ToHashSet();
        Assert.Equal(before.Length, after.Length);
        var gate = Assert.Single(
            Enumerable.Range(0, before.Length), at => before[at] != after[at] && !allowed.Contains(at));
        Assert.Equal((0x16, 0x17), (before[gate], after[gate]));
    }

    private static string Outcome(byte[] image, int[]? source)
    {
        var site = Assembly.Load(image).GetType("Site")!;
        string text;
        try
        {
            text = (string)site.GetMethod("Run")!.Invoke(null, [source])!;
        }
        catch (TargetInvocationException thrown)
        {
            var cause = thrown.InnerException!;
            while (cause is TypeInitializationException { InnerException: { } inner })
            {
                cause = inner;
            }

            text = cause.GetType() + cause.Message;
        }

        return text + " " + site.GetField("Seen")!.GetValue(null);
    }
}
