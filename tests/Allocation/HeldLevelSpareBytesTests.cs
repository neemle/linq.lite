using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class HeldLevelSpareBytesTests
{
    private const string Program = """
        using System;
        using System.Linq;
        using System.Reflection;
        using System.Reflection.Emit;
        using System.Runtime.CompilerServices;

        var data = new[] { 1, 2, 3 };
        Func<int, int> f = x => x;
        Func<int, bool> p = x => true;
        @ROWS@
        var weak = Collectible.Build();
        for (var round = 0; round < 10 && weak.IsAlive; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Console.WriteLine("alive|" + weak.IsAlive);

        static class Cost
        {
            public static long Steady(Action[] alternate)
            {
                for (var warm = 0; warm < 200; warm++) foreach (var call in alternate) call();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var round = 0; round < 1000; round++) foreach (var call in alternate) call();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / (1000 * alternate.Length);
            }

            public static void Row(string name, Action[] fused, Action[] linq) =>
                Console.WriteLine(name + "|" + Steady(fused) + "|" + Steady(linq));
        }

        static class G
        {
            public static int Fused<T, U>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, U> g) =>
                a.Select(f).Where(p).Select(g).Where(x => true).Count();

            public static int Linq<T, U>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, U> g) =>
                Enumerable.Count(Enumerable.Where(Enumerable.Select(Enumerable.Where(Enumerable.Select(a, f), p), g),
                    x => true));
        }

        interface ICall
        {
            int Fused();

            int Linq();
        }

        sealed class Closed<U> : ICall
        {
            readonly int[] data = { 1, 2, 3 };
            readonly Func<int, int> f = x => x;
            readonly Func<int, bool> p = x => true;
            readonly Func<int, U> g = x => default!;

            public int Fused() => G.Fused(data, f, p, g);

            public int Linq() => G.Linq(data, f, p, g);
        }

        static class Collectible
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Build()
            {
                var assembly = AssemblyBuilder.DefineDynamicAssembly(
                    new AssemblyName("Dyn"), AssemblyBuilderAccess.RunAndCollect);
                var builder = assembly.DefineDynamicModule("Dyn")
                    .DefineType("Result", TypeAttributes.Public | TypeAttributes.Class);
                builder.DefineDefaultConstructor(MethodAttributes.Public);
                var type = builder.CreateType();
                var call = (ICall)Activator.CreateInstance(typeof(Closed<>).MakeGenericType(type))!;
                var other = (ICall)Activator.CreateInstance(typeof(Closed<>).MakeGenericType(typeof(string)))!;
                Console.WriteLine("collectible|" + Cost.Steady([() => call.Fused(), () => other.Fused()])
                    + "|" + Cost.Steady([() => call.Linq(), () => other.Linq()]));
                return new WeakReference(type);
            }
        }
        @TYPES@
        """;

    private static readonly int[] Counts = [8, 9, 12];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void ResultTypesAtOneLevelBelowAHeldWhereAllocateAtMostWhatSystemLinqDoesAndLetACollectibleTypeGo(
        params string[] properties)
    {
        var result = AllocationConsumer.Run(Source(), properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("alive|False", lines);
        var rows = lines.Where(line => !line.StartsWith("alive", StringComparison.Ordinal))
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(Counts.Length + 1, rows.Length);
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
        Assert.Equal("0", rows.Single(row => row[0] == "types 8")[1]);
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static string Source()
    {
        var rows = new StringBuilder();
        foreach (var count in Counts)
        {
            var types = Enumerable.Range(0, count).ToArray();
            rows.Append("Cost.Row(\"types " + count + "\", " + Calls(types, "Fused") + ", "
                + Calls(types, "Linq") + ");\n");
        }

        var declared = string.Concat(Enumerable.Range(0, Counts.Max())
            .Select(type => "sealed class R" + type + " { public static readonly R" + type + " Instance = new(); }\n"));
        return Program.Replace("@ROWS@", rows.ToString(), StringComparison.Ordinal)
            .Replace("@TYPES@", declared, StringComparison.Ordinal);
    }

    private static string Calls(int[] types, string method) => "new Action[] { "
        + string.Join(", ", types.Select(type => "() => G." + method + "(data, f, p, (Func<int, R" + type
            + ">)(x => R" + type + ".Instance))")) + " }";
}
