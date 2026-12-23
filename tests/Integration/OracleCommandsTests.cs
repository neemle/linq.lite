using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCommandsTests
{
    [Theory]
    [InlineData("oracle-pack")]
    [InlineData("oracle-aot-gate")]
    public void BothCommandsAreRegisteredAndRefuseAnArgumentListOfTheWrongSize(string name)
    {
        var code = Commands.Run([name]);

        Assert.Equal(1, code);
    }

    [Fact]
    public void AnUnknownCommandIsStillUsageAndNeverTheOracleCommands()
    {
        var code = Commands.Run(["oracle-unknown"]);

        Assert.Equal(2, code);
    }
}
