using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkReleaseTests
{
    private const string Program = """
        using System;
        using System.Buffers;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;

        P.Case("closed.where", Closed.Where);
        P.Case("closed.where-select", Closed.WhereSelect);
        P.Case("generic.where", Generic.Where<Item>);
        P.Case("generic.where-select", Generic.WhereSelect<Item>);

        sealed record Item(string Name);

        static class Closed
        {
            public static List<Item> Where(List<Item> a) => a.Select(x => H.Same(x)).Where(x => H.Change(x)).ToList();

            public static List<Item> WhereSelect(List<Item> a) =>
                a.Select(x => H.Same(x)).Where(x => H.Change(x)).Select(x => H.Same(x)).ToList();
        }

        static class Generic
        {
            public static List<T> Where<T>(List<T> a) => a.Select(x => H.Same(x)).Where(x => H.Change(x)).ToList();

            public static List<T> WhereSelect<T>(List<T> a) =>
                a.Select(x => H.Same(x)).Where(x => H.Change(x)).Select(x => H.Same(x)).ToList();
        }

        static class H
        {
            public static Action? Pending;

            public static T Same<T>(T value) => value;

            public static bool Change<T>(T value)
            {
                Pending?.Invoke();
                Pending = null;
                return true;
            }
        }

        static class P
        {
            private const BindingFlags Statics = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            public static void Case(string name, Func<List<Item>, List<Item>> run)
            {
                Show(name + " warm", run(Source("a")));
                var filled = Filled();
                Console.WriteLine("~SLOTS " + filled.Count);
                var seed = ArrayPool<Item>.Shared.Rent(4);
                ArrayPool<Item>.Shared.Return(seed);
                var items = Source("b");
                H.Pending = () => items.Add(new Item("late"));
                try { Show(name + " faulted", run(items)); }
                catch (InvalidOperationException e) { Console.WriteLine(name + " threw " + e.Message); }
                var back = ArrayPool<Item>.Shared.Rent(4);
                Console.WriteLine(name + " same buffer " + ReferenceEquals(seed, back));
                Console.WriteLine(name + " cleared " + Array.TrueForAll(back, item => item is null));
                ArrayPool<Item>.Shared.Return(back);
                Verify(name, filled);
                Show(name + " again", run(Source("c")));
                Verify(name, filled);
            }

            private static List<Item> Source(string prefix) =>
                new() { new(prefix + "1"), new(prefix + "2"), new(prefix + "3"), new(prefix + "4") };

            private static void Show(string label, List<Item> items) =>
                Console.WriteLine(label + " " + string.Join(",", items.Select(item => item.Name).ToArray()));

            private static List<FieldInfo> Filled()
            {
                var found = new List<FieldInfo>();
                foreach (var type in typeof(P).Assembly.GetTypes())
                {
                    if (type.Name.IndexOf("__", StringComparison.Ordinal) < 0) continue;
                    var closed = type.IsGenericTypeDefinition ? type.MakeGenericType(Items(type)) : type;
                    var slot = closed.GetField("t_free", Statics);
                    if (slot?.GetValue(null) is not null) found.Add(slot);
                }

                return found;
            }

            private static Type[] Items(Type open)
            {
                var all = new Type[open.GetGenericArguments().Length];
                Array.Fill(all, typeof(Item));
                return all;
            }

            private static void Verify(string name, List<FieldInfo> slots)
            {
                foreach (var slot in slots)
                {
                    var carrier = slot.GetValue(null);
                    if (carrier is null)
                    {
                        Console.WriteLine("~LEAK " + name + " slot " + slot.DeclaringType!.Name);
                        continue;
                    }

                    foreach (var field in carrier.GetType().GetFields(Fields))
                        if (!field.FieldType.IsValueType && field.GetValue(carrier) is not null)
                            Console.WriteLine("~LEAK " + name + " " + field.Name);
                }
            }
        }
        """;

    [Fact]
    public void AToListThatFailsOnAChangedListReturnsAClearedBufferAndFreesEveryCarrier()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(Outcomes(classic.Output), Outcomes(generated.Output));
        Assert.Equal(4, Outcomes(generated.Output).Count(line => line.Contains(" threw ", StringComparison.Ordinal)));
        Assert.All(Outcomes(generated.Output), line => Assert.DoesNotContain("False", line, StringComparison.Ordinal));
        Assert.DoesNotContain("~LEAK", generated.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("~SLOTS 0" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
    }

    private static string[] Outcomes(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith('~')),
    ];
}
