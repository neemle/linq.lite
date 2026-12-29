using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OverflowContextTests
{
    private const string Shapes = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        static class Shapes
        {
            public static int Run(int[] a, List<int> l, int n)
            {
                var s = 0;
                s += a.Skip(n).Take(n).Count() + l.Skip(n).Take(n).Sum() + a.Take(n).Skip(1).Last();
                s += l.Skip(n).ToList().Count + a.Skip(n).ToArray().Length + (l.Skip(1).Contains(n) ? 1 : 0);
                s += l.Skip(n).ElementAt(1) + a.Take(n).Single() + l.Take(n).Last(x => x > 1);
                s += a.Select(x => x + 1).Skip(n).Count() + l.Select(x => x + 1).Skip(1).ToArray().Length;
                s += a.Skip(n).Select(x => x + 1).ToList().Count + l.Take(n).Select(x => x + 1).ElementAt(n);
                s += a.Where(x => x > 1).Skip(n).Take(n).Count() + l.Where(x => x > 1).Skip(n).First();
                s += a.Where(x => x > 1).Take(n).ElementAt(1) + l.Where(x => x > 1).Take(n).Sum();
                s += a.Skip(1).Where(x => x > 1).Sum() + l.Skip(1).Where(x => x > 1).ToList().Count;
                s += a.Where(x => x > 1).ToList().Count + l.Where(x => x > 1).ToArray().Length;
                s += a.Select(x => x + 1).ToArray().Length + l.Select(x => x + 1).ToList().Count;
                s += a.Select((x, i) => x + i).Sum() + a.Where((x, i) => i > 1).ElementAt(n);
                s += a.Append(1).Count() + l.Prepend(1).ToArray().Length + a.Concat(l).ToArray().Length;
                s += a.Append(1).Prepend(2).ToList().Count + a.Concat(a).Append(1).Count();
                s += a.Select(x => x + 1).Last() + a.Where(x => x > 1).Last() + l.Select(x => x + 1).First();
                return s + a.Where(x => x > 1).Select(x => x + 1).Count(x => x > 2);
            }

            public static int Open<T>(T[] a, List<T> l, Func<T, T> f, Func<T, bool> p, int n)
            {
                var s = a.Select(f).Select(f).ElementAt(n) is null ? 0 : 1;
                s += a.Where(p).Select(f).Where(p).ToList().Count + l.Select(f).Where(p).Count(p);
                s += a.Skip(n).Take(n).Count() + l.Where(p).Skip(n).Count() + a.Select(f).ToArray().Length;
                return s + (a.Select(f).Where(p).Last() is null ? 0 : 1) + (l.Where(p).Contains(a[0]) ? 1 : 0);
            }

            public static int Later(int[] a, List<int> l, int[] t, List<int> u, int n)
            {
                var s = a.Take(2..7).Count() + a.Take(1..^1).Count() + l.Take(^4..).Sum() + a.Take(..^3).Last();
                s += a.Where(x => x > 2).Take(^3..).Sum() + l.Where(x => x > 2).Take(..^3).Sum();
                s += a.Where(x => x > 2).Take(1..^1).Count() + l.Where(x => x > 2).Take(1..^1).Last();
                s += a.Where(x => x > 2).Take(^3..).ToArray().Length + a.Take(1..^1).Take(^3..).Sum();
                s += a.Select(x => x + 1).Take(^4..).Sum() + l.Take(1..^1).Skip(2).Sum();
                s += a.Take(^4..).ToList().Count + a.Where(x => x > 2).Append(8).ToArray().Length;
                s += l.Select(x => x + 1).Concat(t).ToArray().Length + a.Where(x => x > 2).Append(8).Count();
                s += a.Select(x => x + 1).Prepend(8).ToList().Count + a.Where(x => x > 2).Append(8).ElementAt(n);
                s += a.Concat(t).ElementAt(n) + l.Prepend(8).ElementAt(n) + a.Concat(u).Last();
                s += a.Where(x => x > 2).Select(x => x + 1).Append(8).Prepend(7).Count();
                s += a.Where(x => x > 2).Append(8).Contains(n) ? 1 : 0;
                return s + a.Where(x => x > 2).Concat(u).First();
            }

            public static int Roots(HashSet<int> h, Queue<int> q, string w, int[,] g, ArraySegment<int> p, int n)
            {
                var s = h.Where(x => x > 1).Count() + h.Count(x => x > 1) + h.Select(x => x + 1).Sum();
                s += q.Select(x => x + 1).ToList().Count + q.Where(x => x > 1).ToArray().Length + q.Last();
                s += w.Where(c => c > 'a').Count() + w.Select(c => c + 1).Sum() + w.Last(c => c > 'a');
                s += g.Cast<int>().Where(x => x > 1).Count() + g.Cast<int>().Select(x => x + 1).Skip(1).First();
                s += g.Cast<int>().ToArray().Length + p.Where(x => x > 1).Sum() + p.Skip(n).Take(n).Count();
                return s + h.Skip(n).Take(n).Count() + q.Where(x => x > 1).Skip(n).First() + h.Last(x => x > n);
            }
        }
        """;

    private const string Wrapped = """
        using System.Collections.Generic;
        using System.Linq;

        static class Wrapped
        {
            public static void Main()
            {
            }

            public static int Appended(int[] a, int x, int n, int m)
            {
                var s = a.Append(x).Skip(n).Count() + a.Append(x).Take(m).Count()
                    + a.Prepend(x).Skip(n).Take(m).Count();
                s += a.Append(x).Skip(n).First() + a.Prepend(x).Take(m).FirstOrDefault();
                s += (a.Append(x).Skip(n).Any() ? 1 : 0) + a.Append(x).Skip(n).Take(m).ElementAt(n);
                s += a.Prepend(x).Skip(n).ElementAtOrDefault(m) + a.Append(x).Skip(n).Last();
                s += a.Append(x).Take(m).LastOrDefault() + a.Append(x).Skip(n).ToArray().Length;
                s += a.Prepend(x).Take(m).ToList().Count + a.Append(x).Skip(n).Sum() + a.Append(x).Take(m).Max();
                s += a.Append(x).Skip(n).Select(v => v + 1).Count() + a.Append(x).Skip(n).Select(v => v + 1).Last();
                s += a.Append(x).Select(v => v + 1).Skip(n).ElementAt(m)
                    + a.Append(x).Skip(n).Contains(x).GetHashCode();
                return s + a.Append(x).Skip(n).Append(x).Take(m).Count();
            }

            public static int Joined(int[] a, int[] b, List<int> l, List<int> u, int n, int m)
            {
                var s = a.Concat(b).Skip(n).Count() + l.Concat(u).Take(m).Count() + a.Concat(l).Skip(n).Take(m).Sum();
                s += a.Concat(b).Skip(n).First() + l.Concat(u).Take(m).FirstOrDefault() + a.Concat(u).Skip(n).Last();
                s += a.Concat(b).Skip(n).ElementAt(m) + l.Concat(u).Skip(n).Take(m).ElementAtOrDefault(n);
                s += l.Concat(b).Take(m).LastOrDefault() + a.Concat(b).Skip(n).ToArray().Length;
                s += l.Concat(u).Skip(n).ToList().Count + (a.Concat(b).Take(m).Any() ? 1 : 0);
                s += a.Concat(b).Skip(n).Select(v => v + 1).Sum() + a.Concat(b).Append(n).Skip(n).Take(m).Count();
                s += a.Concat(b).ElementAt(n) + l.Concat(u).ElementAtOrDefault(n) + l.Append(n).ElementAt(m);
                s += a.Concat(b).Prepend(n).Skip(m).Last() + l.Prepend(n).Take(m).Last(v => v > n);
                return s + l.Append(n).Skip(n).Count() + l.Append(n).Skip(n).Last() + l.Prepend(n).Skip(n).ElementAt(m);
            }

            public static double Rest(int[] a, List<int> l, string w, double[] d, int[] b, int n)
            {
                double s = a.SequenceEqual(b) ? 1 : 0;
                s += (a.Where(v => v > 1).SequenceEqual(l) ? 1 : 0) + (a.SequenceEqual(b.Select(v => v)) ? 1 : 0);
                s += w.Count(c => c > 'a') + w.ElementAt(n) + w.Last()
                    + w.Concat(w).ElementAt(n) + w.Append('a').Last();
                s += a.Average() + d.Where(v => v > 1).Average() + a.Where(v => v > 1).Average() + d.Average(v => v);
                s += a.GroupBy(v => v % 3).Count() + a.ToLookup(v => v % 3).Count + a.Chunk(n).Count();
                s += a.OrderBy(v => v).ElementAt(n) + a.OrderBy(v => v).Skip(n).Take(n).Sum();
                s += a.Select(v => v).Reverse().Skip(n).First() + l.LastOrDefault(v => v > n);
                return s + a.Take(n..^n).Sum() + a.Where(v => v > 1).Take(^n..).ElementAt(n);
            }
        }
        """;

    public static TheoryData<string> Inheriting => new(
        "i++", "--i", "a + b", "a - b", "a * b", "a += b", "-a", "(int)a", "f(unchecked(a) + b)");

    public static TheoryData<string> Explicit => new(
        "unchecked(i++)", "checked(a + b)", "i = unchecked(i + 1)", "unchecked((uint)a)", "-1", "a < b", "(T)a",
        "unchecked(unchecked(a - b) + 1)");

    [Theory]
    [MemberData(nameof(Inheriting))]
    public void AnOperationOutsideAnExplicitContextIsFound(string expression) =>
        Assert.Single(OverflowContexts.Inherited(Method(expression)));

    [Theory]
    [MemberData(nameof(Explicit))]
    public void AnOperationInAnExplicitContextOrWithoutOverflowIsNotFound(string expression) =>
        Assert.Empty(OverflowContexts.Inherited(Method(expression)));

    [Fact]
    public void NoOperationOfTheEmittedRowsTakesTheOverflowSettingOfTheConsumer()
    {
        var rows = PlanCorpus.Rows().Select(plan => Emitter.Emit(plan).Render()).ToList();

        Assert.NotEmpty(rows);
        Assert.Contains(rows, text => text.Contains("unchecked(", StringComparison.Ordinal));
        Assert.Empty(rows.SelectMany(OverflowContexts.Inherited).Distinct());
    }

    [Fact]
    public void TheGeneratedMethodsCompileToTheSameCodeWithOverflowCheckingOnAndOff() =>
        TheSameCodeEitherWay(Harness.Generate([DocumentCorpus.Source, Shapes]));

    [Fact]
    public void TheGeneratedMethodsOfTheDemoCompileToTheSameCodeWithOverflowCheckingOnAndOff() =>
        TheSameCodeEitherWay(Harness.Generate(DemoProgram.Sources()));

    [Fact]
    public void TheGeneratedMethodsOverAWrapperCompileToTheSameCodeWithOverflowCheckingOnAndOff() =>
        TheSameCodeEitherWay(Harness.Generate([Wrapped]));

    private static void TheSameCodeEitherWay(GeneratedRun run)
    {
        var plain = Bodies(run.Output, false);
        var tested = Bodies(run.Output, true);

        Assert.Empty(run.Sources.SelectMany(OverflowContexts.Inherited).Distinct());
        Assert.NotEmpty(plain.Generated);
        Assert.Equal(plain.Generated, tested.Generated);
        Assert.NotEqual(plain.Written, tested.Written);
    }

    private static string Method(string expression) => "class C { void M() { _ = " + expression + "; } }";

    private static (List<string> Generated, List<string> Written) Bodies(Compilation output, bool tested)
    {
        var options = ((CSharpCompilationOptions)output.Options)
            .WithOptimizationLevel(OptimizationLevel.Release)
            .WithAllowUnsafe(true)
            .WithOverflowChecks(tested);
        using var image = new MemoryStream();
        var emitted = output.WithOptions(options).Emit(image);
        Assert.True(emitted.Success, string.Join('\n', emitted.Diagnostics));
        image.Position = 0;
        using var file = new PEReader(image);
        var reader = file.GetMetadataReader();
        var bodies = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
            .Where(method => method.RelativeVirtualAddress != 0)
            .ToLookup(
                method => IsGenerated(reader, method.GetDeclaringType()),
                method => Text(file, reader, method));
        return ([.. bodies[true]], [.. bodies[false]]);
    }

    private static string Text(PEReader file, MetadataReader reader, MethodDefinition method) =>
        reader.GetString(reader.GetTypeDefinition(method.GetDeclaringType()).Name) + "."
        + reader.GetString(method.Name) + " "
        + Convert.ToHexString(file.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!);

    private static bool IsGenerated(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        while (!type.GetDeclaringType().IsNil)
        {
            type = reader.GetTypeDefinition(type.GetDeclaringType());
        }

        return reader.GetString(type.Namespace).StartsWith(Emitter.GeneratedNamespace, StringComparison.Ordinal);
    }
}
