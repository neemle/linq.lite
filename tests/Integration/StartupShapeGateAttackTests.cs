// Rule 803 FULL pass of LINQ-453, round 2.
using System.Collections.Generic;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StartupShapeGateAttackTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AShapeThatAddsMoreThanOneStaticFailsTheGate(bool generic)
    {
        var regressed = generic ? StartupArm.GenericOn : StartupArm.ShapesOn;
        var costs = new Dictionary<(string Arm, int Sites), StartupCost>();

        foreach (var arm in StartupArm.All)
        {
            foreach (var sites in StartupArm.Counts)
            {
                var slope = arm == StartupArm.Single ? 32 : arm == regressed ? 64 : 0;
                var value = 5000L + sites * slope;
                costs.Add((arm.Name, sites), new StartupCost(value, value));
            }
        }

        var failures = StartupRule.Failures(new StartupTable(costs)).ToList();

        Assert.Equal(2, failures.Count);
    }
}
