using System.Collections.Immutable;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationScannerTests
{
    private const string Once = " | unconditional | not in a loop | can return";

    private const string Holder = "newobj other generated type";

    private const string Flag = " | value test | not in a loop | can return";

    private const string Unknown = " | unrecognised guard | not in a loop | can return";

    private static readonly Lazy<IReadOnlyDictionary<string, ImmutableArray<FoundSite>>> Scanned =
        new(Samples.Scan);

    [Theory]
    [InlineData("Boxes", "box System.Int32" + Once)]
    [InlineData("BoxesTypeParameter", "box T" + Once)]
    [InlineData("MakesArray", "newarr System.Int32[]" + Once)]
    [InlineData("MakesExternalObject", "newobj System.Object" + Once)]
    [InlineData("MakesOwnObject", Holder + Once)]
    [InlineData("MakesSequence", "newobj chain object" + Once)]
    [InlineData("Concatenates", "call System.String::Concat" + Once)]
    [InlineData("CallsThroughTypeParameter", "constrained T" + Once, "callvirt System.Object::ToString" + Once)]
    [InlineData("Rents", "callvirt System.Buffers.ArrayPool`1::Rent" + Once)]
    [InlineData("BuildsException", "newobj System.InvalidOperationException" + Once)]
    [InlineData("Captures", "newobj compiler class" + Once, "newobj System.Func`1" + Once)]
    [InlineData("AllocatesInLoop", Holder + " | value test | in loop | can return")]
    [InlineData("AllocatesAfterLoop", Holder + Flag)]
    [InlineData("CallsAllocatingHelperInLoop", Holder + " | value test | in loop | can return")]
    [InlineData("TakesSequence", "newobj chain object | null test: a value from a slot is null"
        + " | not in a loop | can return")]
    [InlineData("TakesFromSlot", Holder + " | null test: a value from a slot is null | not in a loop | can return")]
    [InlineData("FillsStaticCache", Holder
        + " | null test: a value from a static field is null | not in a loop | can return")]
    [InlineData("FillsSpare", Holder
        + " | null test: a value from an instance field is null | not in a loop | can return")]
    [InlineData("AllocatesForMissingArgument", Holder
        + " | null test: a value from an argument is null | not in a loop | can return")]
    [InlineData("FillsUnlessOfType", Holder
        + " | type test of a value from an instance field: the created type not found | not in a loop | can return")]
    [InlineData("FillsWhenForced", Holder + Unknown)]
    [InlineData("FillsEitherSource", Holder + Unknown)]
    [InlineData("FillsFromOneOfTwo", Holder + Unknown)]
    [InlineData("FillsUnlessAssigned", Holder + Unknown)]
    [InlineData("AllocatesOnFlag", Holder + Flag)]
    [InlineData("AllocatesOnAnswer", Holder + Flag)]
    [InlineData("Rejects", "newobj System.ArgumentException | value test | not in a loop | throw-only")]
    [InlineData("CleansUp", "newobj System.ArgumentException | value test | not in a loop | throw-only")]
    [InlineData("Recovers", "newobj System.ArgumentException" + Flag)]
    [InlineData("AllocatesInHandler", Holder + " | exception handler | not in a loop | can return")]
    [InlineData(
        "AllocatesBeforeFailing",
        "newobj System.InvalidOperationException | unconditional | not in a loop | throw-only",
        Holder + " | unconditional | not in a loop | throw-only")]
    [InlineData("CallsVirtual", Holder + Once)]
    [InlineData(
        "FillsOrMakes",
        Holder + " | null test: a value from an instance field is null | not in a loop | can return",
        Holder + Flag)]
    [InlineData(
        "ThrowsOrReturns",
        "newobj System.InvalidOperationException | value test | not in a loop | throw-only",
        "newobj System.InvalidOperationException" + Flag)]
    public void Every_site_of_a_method_is_listed_with_its_facts(string method, params string[] expected) =>
        Assert.Equal(
            expected.Order(StringComparer.Ordinal),
            Scanned.Value[method].Select(Described).Order(StringComparer.Ordinal));

    [Theory]
    [InlineData("KeepsReference")]
    [InlineData("MakesStruct")]
    [InlineData("MakesLiteral")]
    [InlineData("InvokesDelegate")]
    [InlineData("Adds")]
    public void A_method_that_allocates_nothing_has_no_site(string method) => Assert.Empty(Scanned.Value[method]);

    [Fact]
    public void A_cached_lambda_is_created_behind_its_cache_test()
    {
        var made = Assert.Single(Scanned.Value["CachesLambda"], site => site.What.Subject == "System.Func`1");
        Assert.Equal(Guard.Null(GuardOrigin.StaticField, true), made.How.Guard);
    }

    [Fact]
    public void A_call_of_a_member_outside_the_table_is_unclassified()
    {
        var call = Assert.Single(Scanned.Value["CallsUnclassified"]);
        Assert.Equal("System.Math::Abs", call.What.Subject);
        Assert.True(call.Unclassified);
    }

    [Theory]
    [InlineData("CallsVirtual", "Cases.CallsVirtual > HolderMaker.Make (via virtual)")]
    [InlineData("CallsAllocatingHelperInLoop", "Cases.CallsAllocatingHelperInLoop > Cases.MakesOwnObject")]
    [InlineData("TakesFromSlot", "Cases.TakesFromSlot")]
    public void A_site_is_shown_with_the_calls_that_reach_it(string method, string path) =>
        Assert.Equal(path, Assert.Single(Scanned.Value[method]).Path);

    [Fact]
    public void An_implementation_of_a_generic_interface_is_followed()
    {
        var boxed = Assert.Single(Scanned.Value["CallsGenericInterface"]);
        Assert.Equal("box", boxed.What.Instruction);
        Assert.Equal("Cases.CallsGenericInterface > BoxMaker`1.Make (via virtual)", boxed.Path);
    }

    private static string Described(FoundSite site) =>
        site.What.Instruction + " " + site.What.Subject + " | " + site.How.Text;
}
