using System.Globalization;
using System.Runtime.InteropServices;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrInputTests
{
    [Fact]
    public void TheValgrindArgumentsNameTheToolTheCacheSimulationAndOneOutFilePerProcess()
    {
        string[] command = ["dotnet", "Demo.dll", "--repeat", "a", "0"];
        var arguments = CachegrindRun.Arguments("/work/cg", command, Architecture.Arm64);

        Assert.Equal("--tool=cachegrind", arguments[0]);
        Assert.Equal("--cache-sim=no", arguments[1]);
        Assert.Equal($"--cachegrind-out-file={Path.Join("/work/cg", "cg.out.%p")}", arguments[2]);
        Assert.Equal(command, arguments.Skip(3));
    }

    [Fact]
    public void OnX8664ValgrindAlsoGetsAnAddressFloorAheadOfTheCommand()
    {
        var arguments = CachegrindRun.Arguments("/work/cg", ["dotnet", "Demo.dll"], Architecture.X64);

        Assert.Equal(["--aspace-minaddr=0x200000000", "dotnet", "Demo.dll"], arguments.Skip(3));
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
