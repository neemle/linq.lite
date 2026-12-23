using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocSiteExampleTests
{
    private const string Once = " | unconditional | once | returns";

    private const string Slot = "when a value taken from a slot of a generated type is null";

    private static readonly Lazy<IReadOnlyDictionary<string, WalkResult>> Scanned = new(Scan);

    [Theory]
    [InlineData("Boxes", "Boxing None" + Once)]
    [InlineData("BoxesTypeParameter", "Boxing None" + Once)]
    [InlineData("MakesArray", "ArrayCreation None" + Once)]
    [InlineData("MakesExternalObject", "Creation External" + Once)]
    [InlineData("MakesOwnObject", "Creation Generated" + Once)]
    [InlineData("Concatenates", "StringBuilding None" + Once)]
    [InlineData("CallsThroughTypeParameter", "PossibleBox None" + Once, "StringBuilding None" + Once)]
    [InlineData("InvokesDelegate", "UserDelegate None" + Once)]
    [InlineData("Rents", "AllocatingCall None" + Once)]
    [InlineData("BuildsException", "Creation Exception" + Once)]
    [InlineData("Captures", "Creation Closure" + Once, "DelegateCreation None" + Once)]
    [InlineData("AllocatesInLoop", "Creation Generated | unrecognised guard | loop | returns")]
    [InlineData("AllocatesAfterLoop", "Creation Generated" + Once)]
    [InlineData("CallsAllocatingHelperInLoop", "Creation Generated | unrecognised guard | loop | returns")]
    [InlineData("TakesFromSlot", "Creation Generated | " + Slot + " | once | returns")]
    [InlineData(
        "FillsStaticCache",
        "Creation Generated | when a static field of a generated type is null | once | returns")]
    [InlineData(
        "FillsSpare",
        "Creation Generated | when an instance field of a generated type is null | once | returns")]
    [InlineData("FillsEitherSource", "Creation Generated | unrecognised guard | once | returns")]
    [InlineData("AllocatesOnFlag", "Creation Generated | unrecognised guard | once | returns")]
    [InlineData("AllocatesForMissingArgument", "Creation Generated | unrecognised guard | once | returns")]
    [InlineData("Rejects", "Creation Exception | unrecognised guard | once | throws")]
    [InlineData("AllocatesInHandler", "Creation Generated | exception handler | once | returns")]
    [InlineData(
        "AllocatesBeforeFailing",
        "Creation Exception | unconditional | once | throws",
        "Creation Generated | unconditional | once | throws")]
    [InlineData("CallsVirtual", "Creation Generated" + Once)]
    public void Every_site_of_a_method_is_listed_with_its_flags(string method, params string[] expected) =>
        Assert.Equal(
            expected.Order(StringComparer.Ordinal),
            Scanned.Value[method].Sites.Select(Described).Order(StringComparer.Ordinal));

    [Theory]
    [InlineData("KeepsReference")]
    [InlineData("MakesStruct")]
    [InlineData("MakesLiteral")]
    [InlineData("CallsUnclassified")]
    public void A_method_that_allocates_nothing_has_no_site(string method) =>
        Assert.Empty(Scanned.Value[method].Sites);

    [Fact]
    public void A_cached_lambda_is_created_behind_its_cache_test()
    {
        var made = Assert.Single(
            Scanned.Value["CachesLambda"].Sites,
            site => site.Site.Kind == SiteKind.DelegateCreation);
        Assert.Equal("when a static field is null", made.Flags.Guard.Text);
    }

    [Fact]
    public void A_target_outside_the_table_is_named_as_an_unknown_callee() =>
        Assert.Contains("System.Math::Abs", Scanned.Value["CallsUnclassified"].Unknown);

    [Theory]
    [InlineData("CallsVirtual", "Cases.CallsVirtual > HolderMaker.Make (via virtual)")]
    [InlineData("CallsAllocatingHelperInLoop", "Cases.CallsAllocatingHelperInLoop > Cases.MakesOwnObject")]
    [InlineData("TakesFromSlot", "Cases.TakesFromSlot")]
    public void A_site_is_shown_with_the_calls_that_reach_it(string method, string path) =>
        Assert.Equal(path, Assert.Single(Scanned.Value[method].Sites).Path);

    [Fact]
    public void An_implementation_of_a_generic_interface_is_followed()
    {
        var walked = Scanned.Value["CallsGenericInterface"];
        var boxed = Assert.Single(walked.Sites);
        Assert.Equal(SiteKind.Boxing, boxed.Site.Kind);
        Assert.Equal("Cases.CallsGenericInterface > BoxMaker`1.Make (via virtual)", boxed.Path);
    }

    private static string Described(FoundSite site) =>
        site.Site.Kind + " " + site.Site.Category + " | " + site.Flags.Guard.Text + " | "
        + (site.Flags.InLoop ? "loop" : "once") + " | " + (site.Flags.ThrowOnly ? "throws" : "returns");

    private static IReadOnlyDictionary<string, WalkResult> Scan()
    {
        var result = Harness.Image([AllocSitePrograms.Source]);
        Assert.Empty(result.Diagnostics);
        return AllocationScanner.ScanMethods(
            result.Bytes,
            new CompilationTypeFacts(result.Output),
            AllocSitePrograms.Space,
            AllocSitePrograms.Cases);
    }
}
