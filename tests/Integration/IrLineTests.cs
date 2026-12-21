using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IrLineTests
{
    private const string Sample = "==4242== Cachegrind, a high-precision tracing profiler\n"
        + "==4242== Command: ./Demo --repeat where-select-count 0\n"
        + "==4242== \n"
        + "==4242== I   refs:      1,234,567\n";

    [Fact]
    public void TheNumberOfTheRefsLineIsReadWithoutItsThousandsSeparators()
    {
        Assert.Equal(1234567L, IrLine.Parse(Sample));
    }

    [Fact]
    public void AnUnseparatedNumberIsReadToo()
    {
        Assert.Equal(88L, IrLine.Parse("==1== I refs: 88\n"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("==1== no counters\n")]
    [InlineData("==1== I   refs:      1,2\n==1== I   refs:      3\n")]
    [InlineData("==1== I   refs:      \n")]
    [InlineData("==1== I   refs:      12x\n")]
    [InlineData("==1== I   refs:      -5\n")]
    public void ALogWithoutExactlyOneNumberedRefsLineIsRefused(string log)
    {
        Assert.Throws<ToolFailure>(() => IrLine.Parse(log));
    }
}
