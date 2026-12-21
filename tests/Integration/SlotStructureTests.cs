using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SlotStructureTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;
        using System.Runtime.CompilerServices;

        int[] a = { 1, 2, 3, 4, 5 };
        var list = new List<int>(a);
        Console.WriteLine(Sites.One(a) + Sites.Two(a) + Sites.Three(list) + Sites.Four(a, x => x + 1));
        Console.WriteLine(Sites.Five(a, x => x + 1) + Sites.Six(a, x => x > 1));
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var type in typeof(Sites).Assembly.GetTypes())
        {
            var closed = type;
            if (type.IsGenericTypeDefinition)
            {
                var arguments = new Type[type.GetGenericArguments().Length];
                Array.Fill(arguments, typeof(int));
                closed = type.MakeGenericType(arguments);
            }

            var fields = closed.GetFields(flags);
            if (closed.Name.StartsWith("@WIDE@"))
            {
                var slot = closed.GetMethod("@TAKE@", flags)!;
                var stripes = fields.Count(f => f.Name.StartsWith("@FREE@"));
                var pads = fields.Count(f => f.Name.StartsWith("@PAD@"));
                var noInlining = slot.MethodImplementationFlags.HasFlag(MethodImplAttributes.NoInlining);
                var plain = closed.TypeInitializer is null;
                Console.WriteLine("wide " + stripes + " " + pads + " " + noInlining + " " + plain);
            }
            else if (fields.Any(f => f.Name.StartsWith("@FLAG@")))
            {
                var sites = fields.Count(f => f.Name.StartsWith("@FLAG@"));
                var references = fields.Count(f => !f.FieldType.IsValueType);
                Console.WriteLine("slot " + sites + " " + references + " " + (closed.TypeInitializer is null));
            }
        }

        static class Sites
        {
            public static int One(int[] a) => a.Where(x => x > 1).Count();

            public static int Two(int[] a) => a.Where(x => x > 2).Count();

            public static int Three(List<int> a) => a.Where(x => x > 2).ToList().Count;

            public static int Four<T>(T[] a, Func<T, int> f) => a.Select(f).Where(x => x > 2).Sum();

            public static int Five<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int Six<T>(T[] a, Func<T, bool> f) => a.Where(f).Count();
        }
        """;

    [Fact]
    public void EverySlotClassHoldsOneReferenceStaticPerSiteAndItsStripesSitBehindANotInlinedMethod()
    {
        var generated = Harness.Run(Source());

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var slots = lines.Where(line => line.StartsWith("slot ", StringComparison.Ordinal)).Select(Parts).ToArray();
        var wides = lines.Where(line => line.StartsWith("wide ", StringComparison.Ordinal)).ToArray();
        Assert.True(slots.Length >= 3, generated.Output);
        Assert.All(slots, parts => Assert.Equal(parts[0], parts[1]));
        Assert.All(slots, parts => Assert.Equal("True", parts[2]));
        Assert.Equal(slots.Sum(parts => int.Parse(parts[0])), wides.Length);
        var padding = SlotStripes.Count * (SlotStripes.Apart - 1);
        Assert.All(wides, line => Assert.Equal("wide " + SlotStripes.Count + " " + padding + " True True", line));
    }

    private static string Source() => Program
        .Replace("@WIDE@", SlotStripes.Wide, StringComparison.Ordinal)
        .Replace("@TAKE@", SlotStripes.Take, StringComparison.Ordinal)
        .Replace("@FREE@", SlotStripes.Free, StringComparison.Ordinal)
        .Replace("@PAD@", SlotStripes.Pad, StringComparison.Ordinal)
        .Replace("@FLAG@", SlotStripes.Flag, StringComparison.Ordinal);

    private static string[] Parts(string line) => line.Split(' ')[1..];
}
