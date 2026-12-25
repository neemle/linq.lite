using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The demo report counts the clause calls of a query scenario with the calls after it (LINQ-515).
public sealed class DemoQuerySourcesTests
{
    [Theory]
    [InlineData("(from x in data where x > 2 select x).Count()", "Where,Count")]
    [InlineData("(from x in data where x > 2 select x * 2).Sum()", "Where,Select,Sum")]
    [InlineData("(from x in data where x > 2 where x < 9 select x).ToList()", "Where,Where,ToList")]
    [InlineData("(from x in data select x).Count()", "Select,Count")]
    [InlineData("data.Where(x => x > 2).Count()", "Where,Count")]
    [InlineData("data.Where(x => x > 2) /* .Skip(1) */.Count() // then .Take(1)\n", "Where,Count")]
    public void TheCallsOfAScenarioLineIncludeTheClausesOfItsQuery(string chain, string calls)
    {
        var folder = Directory.CreateTempSubdirectory("demo").FullName;
        File.WriteAllText(Path.Join(folder, "Scenarios.cs"), "    new(\"q\", Gate.Zero, () => " + chain + "),\n");

        var scenario = new DemoSources(folder).Find("q");

        Assert.Equal(calls.Split(','), scenario!.Calls);
    }
}
