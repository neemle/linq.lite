// A shape of its own and a generic site each cache a carrier in one reference static. That block stays at start-up,
// so their arms may add one block of one static and nothing above it; the shared shape may not add a whole one.
using System.Collections.Generic;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StartupResidueTests
{
    // Between 10 and 100 sites, as a NativeAOT run on arm64 read them: 90 one-static classes and 90 sites off.
    private const long Block = 2888;

    private const long Off = 3600;

    [Theory]
    [InlineData(false, 0, 0)]
    [InlineData(true, 0, 0)]
    [InlineData(false, 1, 2)]
    [InlineData(true, 1, 2)]
    public void AShapeOfItsOwnOrAGenericSiteMayAddOneBlockAndNotOneByteMore(bool generic, long above, int failures)
    {
        var off = generic ? StartupArm.GenericOff : StartupArm.ShapesOff;
        var on = generic ? StartupArm.GenericOn : StartupArm.ShapesOn;
        var table = Table(new() { [off.Name] = Off, [on.Name] = Off + Block + above });

        Assert.Equal(failures, StartupRule.Failures(table).Count());
    }

    [Fact]
    public void ASiteOfTheSharedShapeThatAddsAWholeBlockStillFails()
    {
        var table = Table(new() { [StartupArm.Off.Name] = Off, [StartupArm.On.Name] = Off + Block });

        Assert.Equal(2, StartupRule.Failures(table).Count());
    }

    private static StartupTable Table(Dictionary<string, long> grown)
    {
        grown[StartupArm.Single.Name] = Block;
        return new StartupTable(StartupArm.All
            .SelectMany(arm => StartupArm.Counts.Select(sites => (arm.Name, Sites: sites)))
            .ToDictionary(cell => (cell.Name, cell.Sites), cell => Cost(grown, cell.Name, cell.Sites)));
    }

    private static StartupCost Cost(Dictionary<string, long> grown, string arm, int sites)
    {
        var value = 20000 + (sites == 100 ? grown.GetValueOrDefault(arm) : 0);
        return new StartupCost(value, value);
    }
}
