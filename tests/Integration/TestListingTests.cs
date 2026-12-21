using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TestListingTests
{
    private const string Sample =
        """[{"Assembly":"a.dll","DisplayName":"N.C.M(x: 1)","ID":"aa11","Class":"N.C","Method":"M"},"""
        + """{"Assembly":"a.dll","DisplayName":"N.C.M(x: 2)","ID":"bb22","Class":"N.C","Method":"M"}]""";

    [Fact]
    public void TheRunnerOutputWithItsTrailingColourResetIsReadCaseByCase()
    {
        var cases = TestListing.Parse(Sample + "\n\u001b[0m");

        Assert.Equal([new TestCase("aa11", "N.C.M(x: 1)"), new TestCase("bb22", "N.C.M(x: 2)")], cases);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no tests here")]
    [InlineData("[]")]
    [InlineData("""[{"DisplayName":"N.C.M"}]""")]
    [InlineData("""[{"ID":"aa11"}]""")]
    [InlineData("""[{"ID":"","DisplayName":"N.C.M"}]""")]
    [InlineData("""[{"ID":7,"DisplayName":"N.C.M"}]""")]
    [InlineData("""["text"]""")]
    public void AnOutputThatListsNoUsableCaseIsRefused(string output)
    {
        Assert.Throws<ToolFailure>(() => TestListing.Parse(output));
    }

    [Fact]
    public void TheRealListingOfThisAssemblyNamesEveryCaseByAnIdThatIsUnique()
    {
        var cases = OwnListing.Cases;

        var own = typeof(TestListingTests).FullName + ".";

        Assert.Equal(cases.Count, cases.Select(c => c.Id).Distinct().Count());
        Assert.Contains(cases, c => c.DisplayName.StartsWith(own, StringComparison.Ordinal));
    }
}
