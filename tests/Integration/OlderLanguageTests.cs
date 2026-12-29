using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// The same consumer at every language version from 7.3 on, each a real build with warnings as errors.
public sealed class OlderLanguageTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal static class Program
        {
            private static void Main()
            {
                int[] a = { 1, 2, 3, 4, 5, 6 };
                var l = new List<int>(a);
                string[] texts = { "a", "bb", "ccc" };
                (int Id, string Name)[] pairs = { (1, "x"), (2, "y") };
                Show(() => a.Where(x => x > 1).Count());
                Show(() => a.Select(x => x * 2).Where(x => x > 2).Sum());
                Show(() => string.Join(",", a.Where(x => x > 1).ToArray()));
                Show(() => string.Join(",", a.Select(x => x + 1).Where(x => x > 2).ToList()));
                Show(() => string.Join(",", l.Select(x => x + 1).ToArray()));
                Show(() => string.Join(",", l.Select(x => x + 1).Skip(1).ToList()));
                Show(() => string.Join(",", l.Where(x => x > 2).Skip(1).Take(2).ToList()));
                Show(() => l.Where(x => x > 0).Select(x => x + 1).Where(x => x > 2).Select(x => x * 3).Max());
                Show(() => texts.Where(x => x.Length > 5).FirstOrDefault() == null);
                Show(() => texts.Where(x => x.Length > 5).First());
                Show(() => texts.Where((Func<string, bool>)null).Count());
                Show(() => pairs.Where(x => x.Id > 1).Select(x => x.Name).Last());
                Show(() => pairs.Select(x => (x.Name, x.Id)).ToList().Count);
                Show(() => string.Join(",", a.Append(7).ToList()));
                Show(() => a.Concat(l).Count());
                Show(() => a.Select(x => x + 1).Contains(3));
                Show(() => a.Where(x => x > 1).Aggregate(1, (x, y) => x * y));
                Show(() => Open.Kept(texts, x => x.Length > 1).Count);
                Show(() => Open.Mapped(a, x => "t" + x, x => x.Length > 1).Length);
                Show(() => Open.Mapped(texts, x => x.Length, x => x > 1).Length);
            }

            private static void Show(Func<object> call)
            {
                try { Console.WriteLine(call()); }
                catch (ArgumentNullException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                catch (InvalidOperationException e) { Console.WriteLine(e.GetType().Name); }
            }
        }

        internal static class Open
        {
            public static List<T> Kept<T>(T[] items, Func<T, bool> keep) => items.Where(keep).ToList();

            public static U[] Mapped<T, U>(T[] items, Func<T, U> map, Func<U, bool> keep) =>
                items.Where(x => true).Select(map).Where(keep).Select(x => x).ToArray();
        }
        """;

    private const string Attribute = """

        namespace System.Runtime.CompilerServices
        {
            [AttributeUsage(AttributeTargets.Method)]
            internal sealed class InterceptsLocationAttribute : Attribute
            {
                public InterceptsLocationAttribute(int version, string data) { }
            }
        }
        """;

    private static readonly string[] Bare = ["-p:ImplicitUsings=disable", "-p:Nullable=disable"];

    [Theory]
    [InlineData("7.3")]
    [InlineData("8")]
    [InlineData("9")]
    [InlineData("10")]
    [InlineData("11")]
    [InlineData("latest")]
    public void EveryChainIsInterceptedAndAnswersAsSystemLinq(string version) => AssertWhole(Program, version);

    [Theory]
    [InlineData("7.3")]
    [InlineData("10")]
    public void AnAttributeTheConsumerDeclaresIsUsed(string version) => AssertWhole(Program + Attribute, version);

    [Fact]
    public void AnAttributeOfThatNameWithAnotherConstructorKeepsTheChainsOnSystemLinq()
    {
        var other = Attribute.Replace("int version, string data", "string path", StringComparison.Ordinal);

        var result = OffAndOn.Run(Program + other, ["-p:LangVersion=10", .. Bare]);

        Assert.Empty(result.GeneratedFiles);
        Assert.NotEqual(0, OffAndOn.Lines(result, "Refused [ReservedNameTaken]"));
    }

    [Fact]
    public void AVersionBeforeTheOldestKeepsTheChainsOnSystemLinq()
    {
        var result = OffAndOn.Run(Program, ["-p:LangVersion=7.2", .. Bare]);

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(19, OffAndOn.Lines(result, "Refused [LanguageVersionNotSupported]"));
    }

    [Theory]
    [InlineData("7.3", "IntPtr")]
    [InlineData("10", "nint")]
    public void ANativeIntegerIsWrittenInTheNameEveryVersionHas(string version, string element)
    {
        var program = """
            using System;
            using System.Linq;

            internal static class Program
            {
                private static void Main()
                {
                    ELEMENT[] a = { (ELEMENT)1, (ELEMENT)2 };
                    Console.WriteLine(a.Where(x => x != (ELEMENT)1).ToArray().Length);
                    Console.WriteLine(a.Select(x => (Id: x, Size: 1)).ToList().Count);
                }
            }
            """.Replace("ELEMENT", element, StringComparison.Ordinal);

        AssertWhole(program, version, 2);
    }

    [Fact]
    public void AFunctionPointerIsWrittenFromTheVersionThatHasIt()
    {
        const string program = """
            using System;
            using System.Linq;

            internal static unsafe class Program
            {
                private static int Same(int x) => x;

                private static void Main()
                {
                    delegate*<int, int>[][] a = { new delegate*<int, int>[] { &Same }, new delegate*<int, int>[0] };
                    Console.WriteLine(a.Where(x => x.Length > 0).First()[0](5));
                }
            }
            """;

        AssertWhole(program, "9", 1, "-p:AllowUnsafeBlocks=true");
    }

    private static void AssertWhole(string program, string version, int chains = 19, params string[] properties)
    {
        var result = OffAndOn.Run(program, ["-p:LangVersion=" + version, .. Bare, .. properties]);

        var log = BuildDiagnostic.Read(result.ErrorLog);
        Assert.DoesNotContain(log, d => d.Id == ReportDescriptors.RefusedId);
        Assert.Equal(chains, log.Count(d => d.Id == ReportDescriptors.InterceptedId));
    }
}
