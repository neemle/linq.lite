using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class FixedFormatTests
{
    [Theory]
    [InlineData(0.0, 1, "0.0")]
    [InlineData(3.14159, 1, "3.1")]
    [InlineData(3.15, 1, "3.1")]
    [InlineData(0.25, 1, "0.2")]
    [InlineData(0.75, 1, "0.8")]
    [InlineData(1.25, 1, "1.2")]
    [InlineData(1.75, 1, "1.8")]
    [InlineData(2.0, 3, "2.000")]
    [InlineData(0.0625, 3, "0.062")]
    [InlineData(0.1875, 3, "0.188")]
    [InlineData(0.5006, 3, "0.501")]
    public void ADigitCountGivesWhatCPrintfGivesAndRoundsAnExactTieToEven(double value, int digits, string text)
    {
        Assert.Equal(text, FixedFormat.Format(value, digits));
    }
}
