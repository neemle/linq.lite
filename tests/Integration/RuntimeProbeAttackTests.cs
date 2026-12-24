// Provenance: item LINQ-242, rule 803 pass FULL, round 1.
using System.Reflection;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RuntimeProbeAttackTests
{
    [Fact]
    public void RuntimeProbeDoesNotRepeatAnIdenticalObservablePath()
    {
        var method = typeof(UnitRuntimeClassTests).GetMethod(
            "Chains",
            BindingFlags.Static | BindingFlags.NonPublic)!;

        var chains = (List<OperatorKind[]>)method.Invoke(null, null)!;

        foreach (var root in CorpusRoots.All)
        {
            var observed = new HashSet<string>();

            foreach (var chain in chains)
            {
                var state = UnitTable.Start(root);
                var prefix = new List<OperatorKind>();

                foreach (var op in chain)
                {
                    prefix.Add(op);

                    if (state.Next(op) is not { } next)
                    {
                        break;
                    }

                    state = next;
                }

                observed.Add(string.Join(".", prefix));
            }

            Assert.Equal(chains.Count, observed.Count);
        }
    }
}
