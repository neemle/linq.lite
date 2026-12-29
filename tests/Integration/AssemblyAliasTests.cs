// Provenance: LINQ-376, FULL, round 1.
using System.Collections.Generic;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AssemblyAliasTests
{
    [Fact]
    public void AssemblyAttributeUsesAliasOutsideFileScopedNamespace()
    {
        var files = new Dictionary<string, string>
        {
            ["Program.cs"] = """
                int[] a = [1];
                Console.WriteLine(a.Take(1).Count());
                Product.Other.Run();

                public sealed class ProbeAttribute : System.Attribute
                {
                    public ProbeAttribute(System.Type type) { }
                }

                namespace Product.Neemle
                {
                    public sealed class Marker { }
                }
                """,
            ["Other.cs"] = """
                using Neemle = System.Console;

                [assembly: Probe(typeof(Neemle))]

                namespace Product;

                public static class Other
                {
                    public static void Run() =>
                        System.Console.WriteLine(typeof(Neemle.Marker).Name);
                }
                """
        };

        var result = OffAndOn.Run(files);

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(1, OffAndOn.Lines(
            result, "Refused [ReservedNameTaken]"));
    }
}
