using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkReleaseTests
{
    private const string Where = ".Select(x => H.Same(x)).Where(x => H.Change(x)).ToList()";

    private const string WhereSelect = ".Select(x => H.Same(x)).Where(x => H.Change(x)).Select(x => H.Same(x)).ToList()";

    private const string Runtime = """
        sealed record Item(string Name);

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
                var items = Source("b");
                var size = items.Count;
                var seed = ArrayPool<Item>.Shared.Rent(size);
                ArrayPool<Item>.Shared.Return(seed);
                H.Pending = () => items.Add(new Item("late"));
                try { Show(name + " faulted", run(items)); }
                catch (InvalidOperationException e) { Console.WriteLine(name + " threw " + e.Message); }
                var back = ArrayPool<Item>.Shared.Rent(size);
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
                    foreach (var slot in closed.GetFields(Statics))
                        if (slot.IsDefined(typeof(ThreadStaticAttribute), false) && slot.GetValue(null) is not null)
                            found.Add(slot);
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
                        if (!field.FieldType.IsValueType && field.Name != "_spare"
                            && field.GetValue(carrier) is not null)
                            Console.WriteLine("~LEAK " + name + " " + field.Name);
                }
            }
        }
        """;

    [Theory]
    [InlineData(Where, false)]
    [InlineData(WhereSelect, false)]
    [InlineData(Where, true)]
    [InlineData(WhereSelect, true)]
    public void AToListThatFailsOnAChangedListReturnsAClearedBufferAndFreesEveryCarrier(string chain, bool generic)
    {
        var program = Program(chain, generic);
        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(Parity.Links("a" + chain), Parity.InterceptorCount(generated));
        Assert.Contains(Outcomes(classic.Output), line => line.Contains(" threw ", StringComparison.Ordinal));
        Assert.Equal(Outcomes(classic.Output), Outcomes(generated.Output));
        Assert.All(Outcomes(generated.Output), line => Assert.DoesNotContain("False", line, StringComparison.Ordinal));
        Assert.DoesNotContain("~LEAK", generated.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("~SLOTS 0" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
    }

    private static string Program(string chain, bool generic)
    {
        var element = generic ? "T" : "Item";
        var site = generic ? "Site.Run<Item>" : "Site.Run";
        return "using System;\nusing System.Buffers;\nusing System.Collections.Generic;\nusing System.Linq;\n"
            + "using System.Reflection;\n\nP.Case(\"site\", " + site + ");\n\n" + Runtime + "\n\n"
            + "static class Site\n{\n    public static List<" + element + "> Run" + (generic ? "<T>" : string.Empty)
            + "(List<" + element + "> a) =>\n        a" + chain + ";\n}\n";
    }

    private static string[] Outcomes(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith('~')),
    ];
}
