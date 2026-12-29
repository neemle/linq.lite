using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class ExecutableConsumerTests(Candidate candidate)
{
    [Fact]
    public void APlainExecutableIsInterceptedAndPrintsWhatItPrintsWithTheGeneratorOff()
    {
        var result = OffAndOn.App(candidate, ListChainPrograms.Every(5));

        Assert.NotEqual(0, result.Generated);
    }

    [Theory]
    [InlineData("<LinqLiteEnabled>false</LinqLiteEnabled>")]
    [InlineData("<LinqLiteEmbedded>true</LinqLiteEmbedded>")]
    public void APropertyOfTheProjectLeavesItWithNoGeneratedSourceAndTheSameOutput(string property)
    {
        var result = OffAndOn.App(candidate, ListChainPrograms.Every(5), property);

        Assert.Equal(0, result.Generated);
    }
}
