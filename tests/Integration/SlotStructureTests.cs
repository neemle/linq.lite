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
        using System.Reflection.Emit;
        using System.Runtime.CompilerServices;

        int[] a = { 1, 2, 3, 4, 5 };
        var list = new List<int>(a);
        Console.WriteLine(Sites.One(a) + Sites.Two(a) + Sites.Three(list) + Sites.Four(a, x => x + 1));
        Console.WriteLine(Sites.Five(a, x => x + 1) + Sites.Six(a, x => x > 1));
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var types = typeof(Sites).Assembly.GetTypes();
        var tags = types.Where(type => type.IsValueType && Plain(type).StartsWith("Tag")).ToArray();
        foreach (var type in types)
        {
            if (type.Name.StartsWith("@FAR@"))
            {
                foreach (var closed in Close(type, tags))
                {
                    var fields = closed.GetFields(flags);
                    var references = fields.Count(f => !f.FieldType.IsValueType);
                    var plain = closed.TypeInitializer is null;
                    Console.WriteLine("far " + fields.Length + " " + references + " " + plain);
                }
            }
            else if (type.Name.StartsWith("@WIDE@"))
            {
                foreach (var closed in Close(type, tags))
                {
                    var fields = closed.GetFields(flags);
                    var slot = closed.GetMethod("@TAKE@", flags)!;
                    var stripes = fields.Where(f => f.Name.StartsWith("@FREE@")).ToArray();
                    var noInlining = slot.MethodImplementationFlags.HasFlag(MethodImplAttributes.NoInlining);
                    var plain = closed.TypeInitializer is null;
                    Console.WriteLine("wide " + stripes.Length + " " + Gap(stripes) + " " + noInlining + " " + plain);
                }
            }
            else
            {
                var closed = type;
                if (type.IsGenericTypeDefinition)
                {
                    var arguments = new Type[type.GetGenericArguments().Length];
                    Array.Fill(arguments, typeof(int));
                    closed = type.MakeGenericType(arguments);
                }

                var fields = closed.GetFields(flags);
                if (fields.Any(f => f.Name.StartsWith("@MARK@")))
                {
                    var sites = fields.Count(f => f.Name.StartsWith("@MARK@"));
                    var references = fields.Count(f => !f.FieldType.IsValueType);
                    Console.WriteLine("slot " + sites + " " + references + " " + (closed.TypeInitializer is null));
                }
            }
        }

        static string Plain(Type type) => type.Name[(type.Name.IndexOf("__") + 2)..];

        static IEnumerable<Type> Close(Type open, Type[] tags)
        {
            var arity = open.GetGenericArguments().Length;
            var own = arity - (open.DeclaringType?.GetGenericArguments().Length ?? 0);
            if (own == 0)
            {
                var all = new Type[arity];
                Array.Fill(all, typeof(int));
                yield return arity == 0 ? open : open.MakeGenericType(all);
                yield break;
            }

            foreach (var tag in tags.Where(tag => tag.Namespace == open.Namespace))
            {
                var arguments = new Type[arity];
                Array.Fill(arguments, typeof(int));
                arguments[arity - 1] = tag;
                yield return open.MakeGenericType(arguments);
            }
        }

        static long Gap(FieldInfo[] stripes)
        {
            var addresses = stripes.Select(Address).Order().ToArray();
            return addresses.Zip(addresses.Skip(1), (low, high) => high - low).Min();
        }

        static long Address(FieldInfo field)
        {
            var method = new DynamicMethod("address", typeof(long), Type.EmptyTypes, typeof(Sites).Module, true);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldsflda, field);
            il.Emit(OpCodes.Conv_U8);
            il.Emit(OpCodes.Ret);
            return ((Func<long>)method.CreateDelegate(typeof(Func<long>)))();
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
        var wides = lines.Where(line => line.StartsWith("wide ", StringComparison.Ordinal)).Select(Parts).ToArray();
        Assert.True(slots.Length >= 3, generated.Output);
        Assert.All(slots, parts => Assert.Equal(parts[0], parts[1]));
        Assert.All(slots, parts => Assert.Equal("True", parts[2]));
        Assert.Equal(slots.Sum(parts => int.Parse(parts[0])), wides.Length);
        var fars = lines.Where(line => line.StartsWith("far ", StringComparison.Ordinal)).Select(Parts).ToArray();
        Assert.Equal(wides.Length, fars.Length);
        Assert.All(fars, parts => Assert.Equal(["" + SlotStripes.Count, "0", "True"], parts));
        var apart = SlotStripes.Apart * IntPtr.Size;
        foreach (var parts in wides)
        {
            Assert.Equal(SlotStripes.Count, int.Parse(parts[0]));
            Assert.True(long.Parse(parts[1]) >= apart, string.Join(' ', parts));
            Assert.Equal(["True", "True"], parts[2..]);
        }
    }

    private static string Source() => Program
        .Replace("@WIDE@", SlotStripes.Wide, StringComparison.Ordinal)
        .Replace("@FAR@", SlotStripes.Far, StringComparison.Ordinal)
        .Replace("@TAKE@", SlotStripes.Take, StringComparison.Ordinal)
        .Replace("@FREE@", SlotStripes.Free, StringComparison.Ordinal)
        .Replace("@MARK@", SlotStripes.Mark, StringComparison.Ordinal);

    private static string[] Parts(string line) => line.Split(' ')[1..];
}
