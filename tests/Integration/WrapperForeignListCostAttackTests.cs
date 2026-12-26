using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 1 (finding F251-1).
public sealed class WrapperForeignListCostAttackTests
{
    [Fact]
    public void AForeignListDoesNotTouchCarrierSlotOwnership()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Reflection;

            List<int> values = new Derived { 1, 2 };
            Console.WriteLine(values.Append(3).Count());

            foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
            {
                foreach (var field in type.GetFields(
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic))
                {
                    if (field.Name.StartsWith("s_mark", StringComparison.Ordinal)
                        && field.FieldType == typeof(int)
                        && (int)field.GetValue(null)! != 0)
                    {
                        Console.WriteLine("carrier slot touched");
                    }
                }
            }

            sealed class Derived : List<int> { }
            """;

        var generated = Parity.Intercepted(source, chains: ["values.Append(3).Count()"]);

        Assert.Null(generated.Failure);
    }
}
