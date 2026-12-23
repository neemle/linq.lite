using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TestShardCommandTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("test-shard-");

    [Theory]
    [InlineData("")]
    [InlineData("10.0.x tests/Allocation 0/2")]
    [InlineData("10.0.x tests/Allocation 0/2 out extra")]
    public void TheCommandNeedsTheChannelTheProjectTheShardAndTheOutputDirectory(string arguments)
    {
        using var error = new StringWriter();

        var code = Commands.Run(["test-shard", .. arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries)], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "usage: test-shard <channel> <test project directory> ");
        GateAssert.Names(error.ToString(), "<index>/<count> <out dir>");
    }

    [Theory]
    [InlineData("2/2")]
    [InlineData("0/0")]
    [InlineData("a/b")]
    [InlineData("1")]
    public void AShardThatIsNoIndexBelowACountIsRefusedBeforeAnythingIsListed(string shard)
    {
        using var output = new StringWriter();
        var command = new TestShardCommand(new ToolContext(output, _ => null));

        var failure = Assert.Throws<ToolFailure>(() => command.Run(["10.0.x", work.FullName, shard, work.FullName]));

        GateAssert.Names(failure.Message, $"'{shard}'");
    }

    [Fact]
    public void AProjectDirectoryWithoutABuiltExecutableIsRefusedByName()
    {
        using var output = new StringWriter();
        var command = new TestShardCommand(new ToolContext(output, _ => null));

        var failure = Assert.Throws<ToolFailure>(() => command.Run(["10.0.x", work.FullName, "0/2", work.FullName]));

        GateAssert.Names(failure.Message, "expected one built");
        Assert.Empty(output.ToString());
    }

    [Fact]
    public void TheShardPlanCommandIsRegistered()
    {
        using var error = new StringWriter();

        var code = Commands.Run(["shard-plan"], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "usage: shard-plan <trx dir> <max count>");
    }

    public void Dispose()
    {
        work.Delete(true);
    }
}
