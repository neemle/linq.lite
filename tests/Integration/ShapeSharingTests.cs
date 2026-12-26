using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShapeSharingTests
{
    public static TheoryData<string> SharedRows => [.. ShapeSharingPrograms.Shared.Select(row => row.Name)];

    public static TheoryData<string> ApartRows => [.. ShapeSharingPrograms.Apart.Select(row => row.Name)];

    [Theory]
    [MemberData(nameof(SharedRows))]
    public void SitesOfOneShapeShareOneDeclarationAndKeepTheirOwnMethodsAndSlots(string name)
    {
        var row = ShapeSharingPrograms.Shared.Single(candidate => candidate.Name == name);
        var source = ShapeSharingPrograms.Source(row.Statements);

        var result = Parity.Intercepted(source);

        var shared = Assert.Single(result.GeneratedSources);
        Assert.Equal(row.Sites, GeneratedShapes.Slots(shared));
        var links = GeneratedShapes.Locations([shared]).Length;
        Assert.Equal(links, GeneratedShapes.ThinMethods(shared).Distinct().Count());
        AssertEveryReportedLinkHasOneLocation(source, result);
    }

    [Theory]
    [MemberData(nameof(ApartRows))]
    public void ShapesThatDifferStayInTheirOwnSourcesAndAnswerAsSystemLinq(string name)
    {
        var row = ShapeSharingPrograms.Apart.Single(candidate => candidate.Name == name);
        var source = ShapeSharingPrograms.Source(row.Statements);

        var result = Parity.Intercepted(source);

        Assert.Equal(2, result.GeneratedSources.Length);
        Assert.Equal(2, result.GeneratedNames.Distinct().Count());
        Assert.Equal(2, result.GeneratedSources.Select(GeneratedShapes.SharedPart).Distinct().Count());
        Assert.All(result.GeneratedSources, text => Assert.Equal(1, GeneratedShapes.Slots(text)));
        AssertEveryReportedLinkHasOneLocation(source, result);
    }

    [Fact]
    public void SitesInTwoFilesShareOneSourceWithOneLocationForEveryLink()
    {
        var result = Harness.Run(Program("A", "B"));

        Assert.Empty(result.Diagnostics);
        var shared = Assert.Single(result.GeneratedSources);
        Assert.Equal(2, GeneratedShapes.Slots(shared));
        var locations = GeneratedShapes.Locations([shared]);
        Assert.Equal(4, locations.Distinct().Count());
        Assert.Equal(4, locations.Length);
    }

    [Fact]
    public void TheOrderOfTheSyntaxTreesChangesNoNameAndNothingButTheFileNameInALocation()
    {
        var sources = Program("A", "B");

        var forward = Harness.Run(sources);
        var backward = Harness.Run(sources.Reverse().ToArray());

        Assert.Empty(forward.Diagnostics);
        Assert.Empty(backward.Diagnostics);
        Assert.Equal(ByName(forward), ByName(backward));
    }

    [Fact]
    public void AnAddedSiteOfASharedShapeAddsItsMethodSlotAndLocationsOnly()
    {
        var before = Harness.Run(Program("A", "B"));
        var after = Harness.Run(Program("A", "B", "C"));

        var old = Assert.Single(before.GeneratedSources);
        var grown = Assert.Single(after.GeneratedSources);
        Assert.Equal(before.GeneratedNames, after.GeneratedNames);
        Assert.Equal(GeneratedShapes.SharedPart(old), GeneratedShapes.SharedPart(grown));
        Assert.Equal(2, GeneratedShapes.Slots(old));
        Assert.Equal(3, GeneratedShapes.Slots(grown));
        Assert.Subset(GeneratedShapes.ThinMethods(grown).ToHashSet(), GeneratedShapes.ThinMethods(old).ToHashSet());
        Assert.Equal(
            3 * GeneratedShapes.Locations([old]).Length,
            2 * GeneratedShapes.Locations([grown]).Length);
    }

    [Fact]
    public void AMovedSiteChangesItsLocationsAndNoSharedDeclaration()
    {
        var sources = Program("A");
        var moved = new[] { sources[0], "\n\n" + sources[1].Replace("class A", "class  A", StringComparison.Ordinal) };

        var before = Harness.Run(sources);
        var after = Harness.Run(moved);

        var old = Assert.Single(before.GeneratedSources);
        var shifted = Assert.Single(after.GeneratedSources);
        Assert.Equal(before.GeneratedNames, after.GeneratedNames);
        Assert.Equal(GeneratedShapes.SharedPart(old), GeneratedShapes.SharedPart(shifted));
        Assert.NotEqual(GeneratedShapes.Locations([old]), GeneratedShapes.Locations([shifted]));
    }

    [Fact]
    public void AShapeThatKeepsItsSlotInItsTypeIsNotEmittedForTwoSites()
    {
        var plan = EmitterPlans.Generic("S");

        Assert.Null(Emitter.ShareKey(plan));
        Assert.Throws<ArgumentException>(() => Emitter.Emit([plan, plan]));
    }

    private static string[] Program(params string[] classes) =>
        [ShapeSharingPrograms.Entry(classes), .. classes.Select(ShapeSharingPrograms.Chain)];

    private static SortedDictionary<string, string> ByName(HarnessResult result) =>
        new(
            result.GeneratedNames.Zip(result.GeneratedSources)
                .ToDictionary(pair => pair.First, pair => GeneratedShapes.WithoutFileNames(pair.Second)),
            StringComparer.Ordinal);

    private static void AssertEveryReportedLinkHasOneLocation(string source, HarnessResult result)
    {
        var reported = GeneratedShapes.ReportedLocations(source, Harness.Report(source));

        Assert.NotEmpty(reported);
        Assert.Equal(reported, GeneratedShapes.Locations(result.GeneratedSources));
    }
}
