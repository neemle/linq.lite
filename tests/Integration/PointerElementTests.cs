using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PointerElementTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        unsafe
        {
            int one = 1, two = 2;
            int*[][] a = { new int*[] { &one, &two }, new int*[] { &two }, new int*[0] };
            var l = new List<int*[]>(a);
            delegate*<int, int, int>[][] f = { new delegate*<int, int, int>[] { &F.Add, &F.Take }, new[] { a.Length > 0
                ? (delegate*<int, int, int>)&F.Take : &F.Add } };
            Outer<int*[]>.Inner[] n = { new() { V = 4 }, new() { V = 5 } };

            Console.WriteLine(a.Where(x => x.Length > 0).Count());
            Console.WriteLine(*a.Where(x => x.Length > 0).Last()[0]);
            Console.WriteLine(l.Select(x => x.Length).Sum());
            Console.WriteLine(l.Skip(1).ToArray()[0].Length);
            Console.WriteLine(l.Where(x => x.Length > 1).Select(x => new long*[x.Length]).ToList()[0].Length);
            Console.WriteLine(f.Where(x => x.Length > 1).First()[1](5, 3));
            Console.WriteLine(f.Select(x => x[0](5, 3)).Max());
            Console.WriteLine(n.Where(x => x.V > 4).Single().V);
            Console.WriteLine(new[] { 1, 2 }.Where(x => x > 1).Aggregate(new int*[2], (t, x) => t).Length);
            Console.WriteLine(F.Of(new[] { 1, 2, 3 }));
        }

        static unsafe class F
        {
            public static int Add(int x, int y) => x + y;

            public static int Take(int x, int y) => x - y;

            public static int Of<T>(T[] source) where T : unmanaged =>
                source.Select(x => new T*[1]).Where(x => x.Length == 1).Count();
        }

        class Outer<T>
        {
            public class Inner
            {
                public int V { get; init; }
            }
        }
        """;

    private const string Unsafe = "-p:AllowUnsafeBlocks=true";

    [Fact]
    public void AnArrayOfPointersOrOfFunctionPointersIsAnElementResultAndAccumulator()
    {
        var on = OffAndOn.Run(Program, Unsafe, "-p:ReportOn=true");

        var chains = BuildDiagnostic.Read(on.ErrorLog).Where(d => d.Id == ReportDescriptors.InterceptedId);
        Assert.Equal(10, chains.Count());
        Assert.DoesNotContain(BuildDiagnostic.Read(on.ErrorLog), d => d.Id == ReportDescriptors.RefusedId);
    }

    [Fact]
    public void AnArrayOfFunctionPointersIsTheResultOfASelect()
    {
        const string program = """
            using System;
            using System.Linq;

            unsafe
            {
                delegate*<int, int>[][] f = { new delegate*<int, int>[1], new delegate*<int, int>[0] };
                Console.WriteLine(f.Select(x => new delegate*<int, int>[x.Length + 1]).ToList()[0].Length);
                Console.WriteLine(f.Where(x => x.Length > 0).Select(x => x).First().Length);
                Console.WriteLine(new[] { 3 }.Select(x => new delegate*<int, int>[x]).ToArray()[0].Length);
            }
            """;

        var on = OffAndOn.Run(program, Unsafe, "-p:ReportOn=true");

        var reported = BuildDiagnostic.Read(on.ErrorLog);
        Assert.Equal(3, reported.Count(d => d.Id == ReportDescriptors.InterceptedId));
        Assert.DoesNotContain(reported, d => d.Id == ReportDescriptors.RefusedId);
    }

    [Fact]
    public void WithoutTheUnsafeOptionATypeWithAPointerInItIsNotWrittenAndTheReportSaysWhy()
    {
        var refused = Assert.Single(ReportReader.Chains(Harness.Reported("""
            using System;
            using System.Linq;

            unsafe
            {
                int*[][] a = { new int*[1], new int*[2] };
                Console.WriteLine(a.Where(x => x.Length > 1).Count());
            }
            """)));

        Assert.Equal(ReportDescriptors.RefusedId, refused.Id);
        Assert.Equal("TypeNotNameable", refused.Reason);
    }
}
