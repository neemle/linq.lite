using System.Globalization;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrInputTests
{
    [Fact]
    public void TheValgrindArgumentsNameTheToolTheCacheSimulationAndOneOutFilePerProcess()
    {
        var arguments = CachegrindRun.Arguments("/work/cg", ["dotnet", "Demo.dll", "--repeat", "a", "0"]);

        Assert.Equal("--tool=cachegrind", arguments[0]);
        Assert.Equal("--cache-sim=no", arguments[1]);
        Assert.Equal($"--cachegrind-out-file={Path.Combine("/work/cg", "cg.out.%p")}", arguments[2]);
        Assert.Equal(["dotnet", "Demo.dll", "--repeat", "a", "0"], arguments.Skip(3));
    }

    [Fact]
    public void TheModelNameOfTheLscpuOutputIsTheHostCpu()
    {
        var text = "Architecture:  x86_64\nModel name:            Test Cpu 7763\nThread(s) per core: 2\n";

        Assert.Equal("Test Cpu 7763", HostCpu.FromLscpu(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Architecture: x86_64\n")]
    [InlineData("Model name:   \n")]
    public void AnOutputWithoutAModelNameGivesUnknown(string text)
    {
        Assert.Equal("unknown", HostCpu.FromLscpu(text));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("200000")]
    public void APositiveWholeNumberOfCallsIsAccepted(string text)
    {
        Assert.Equal(long.Parse(text, CultureInfo.InvariantCulture), InstrCalls.Parse(text));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("ten")]
    public void ACallCountThatIsNotPositiveAndWholeIsRefused(string text)
    {
        Assert.Throws<ToolFailure>(() => InstrCalls.Parse(text));
    }
}
