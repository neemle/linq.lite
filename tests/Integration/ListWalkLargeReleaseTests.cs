using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkLargeReleaseTests
{
    private const string Where = ".Select(x => H.Same(x)).Where(x => H.Change(x)).ToList()";

    private const string WhereSelect =
        ".Select(x => H.Same(x)).Where(x => H.Change(x)).Select(x => H.Same(x)).ToList()";

    private const string Runtime = """
        sealed record Item(string Name);

        static class H
        {
            public static Action? Pending;
            public static int Calls;
            public static int FaultAt;

            public static T Same<T>(T value) => value;

            public static bool Change<T>(T value)
            {
                if (++Calls == FaultAt) Pending?.Invoke();
                return true;
            }
        }

        static class P
        {
            private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            public static void Case(string name, Func<List<Item>, List<Item>> run)
            {
                H.FaultAt = -1;
                Console.WriteLine(name + " warm " + run(Source()).Count);
                H.Calls = 0;
                H.FaultAt = 30;
                var items = Source();
                var small = ArrayPool<Item>.Shared.Rent(16);
                var large = ArrayPool<Item>.Shared.Rent(32);
                ArrayPool<Item>.Shared.Return(small);
                ArrayPool<Item>.Shared.Return(large);
                H.Pending = () => items.Add(new Item("late"));
                try { Console.WriteLine(name + " faulted " + run(items).Count); }
                catch (InvalidOperationException e) { Console.WriteLine(name + " threw " + e.Message); }
                H.Pending = null;
                var backSmall = ArrayPool<Item>.Shared.Rent(16);
                var backLarge = ArrayPool<Item>.Shared.Rent(32);
                Console.WriteLine(name + " same 16 " + ReferenceEquals(small, backSmall));
                Console.WriteLine(name + " same 32 " + ReferenceEquals(large, backLarge));
                Console.WriteLine(name + " cleared 16 " + Array.TrueForAll(backSmall, item => item is null));
                Console.WriteLine(name + " cleared 32 " + Array.TrueForAll(backLarge, item => item is null));
                ArrayPool<Item>.Shared.Return(backSmall);
                ArrayPool<Item>.Shared.Return(backLarge);
                H.FaultAt = -1;
                Console.WriteLine(name + " again " + run(Source()).Count);
                Console.WriteLine(name + " cleared after the answer " + Cleared());
                Verify();
            }

            // No LINQ: only the chain of the site is intercepted.
            private static List<Item> Source()
            {
                var made = new List<Item>();
                for (var index = 0; index < 40; index++) made.Add(new Item("i" + index));
                return made;
            }

            private static Type[] Items(Type open)
            {
                var made = new Type[open.GetGenericArguments().Length];
                Array.Fill(made, typeof(Item));
                return made;
            }

            private static bool Cleared()
            {
                var small = ArrayPool<Item>.Shared.Rent(16);
                var large = ArrayPool<Item>.Shared.Rent(32);
                var clear = Array.TrueForAll(small, item => item is null)
                    && Array.TrueForAll(large, item => item is null);
                ArrayPool<Item>.Shared.Return(small);
                ArrayPool<Item>.Shared.Return(large);
                return clear;
            }

            private static void Verify()
            {
                foreach (var type in typeof(P).Assembly.GetTypes())
                {
                    if (type.Name.IndexOf("__", StringComparison.Ordinal) < 0) continue;
                    var closed = type.IsGenericTypeDefinition ? type.MakeGenericType(Items(type)) : type;
                    foreach (var slot in closed.GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                    {
                        if (!slot.Name.StartsWith("s_free")
                            || slot.DeclaringType!.Name.StartsWith("Wide")) continue;
                        var node = slot.GetValue(null);
                        if (node is null) Console.WriteLine("~LEAK slot " + closed.Name);
                        for (; node is not null; node = node.GetType().GetField("_spare", Fields)?.GetValue(node))
                            foreach (var field in node.GetType().GetFields(Fields))
                                if (!field.FieldType.IsValueType && field.Name is not ("_spare" or "_prev" or "Sibling")
                                    && field.GetValue(node) is not null)
                                    Console.WriteLine("~LEAK " + node.GetType().Name + " " + field.Name);
                    }
                }
            }
        }
        """;

    [Theory]
    [InlineData(Where, false)]
    [InlineData(WhereSelect, false)]
    [InlineData(Where, true)]
    [InlineData(WhereSelect, true)]
    public void AFortyItemToListThatFailsReturnsClearedSegmentsAndKeepsNoReferenceInAnyLevel(
        string chain,
        bool generic)
    {
        var program = Program(chain, generic);
        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Parity.Links("a" + chain), Parity.InterceptorCount(generated));
        Assert.Equal(Outcomes(classic.Output), Outcomes(generated.Output));
        Assert.Contains("site threw", generated.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("~LEAK", generated.Output, StringComparison.Ordinal);
        Assert.Contains("same 16 True", generated.Output, StringComparison.Ordinal);
        Assert.Contains("same 32 True", generated.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("False", generated.Output, StringComparison.Ordinal);
        Assert.Contains("cleared 16 True", generated.Output, StringComparison.Ordinal);
        Assert.Contains("cleared 32 True", generated.Output, StringComparison.Ordinal);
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
            .Where(line => !line.StartsWith('~') && !line.Contains(" same ") && !line.Contains(" cleared ")),
    ];
}
