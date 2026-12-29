using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class StrictConsumerTests(Candidate candidate)
{
    private const string Strictest =
        "<AnalysisLevel>latest-all</AnalysisLevel>"
        + "<InterceptorsNamespaces>$(InterceptorsNamespaces);Consumer.Own</InterceptorsNamespaces>";

    [Fact]
    public void AConsumerWithItsOwnInterceptorsNamespaceAndEveryAnalyzerRuleBuildsClean()
    {
        var result = OffAndOn.App(candidate, ListChainPrograms.Every(5), Strictest);

        Assert.NotEqual(0, result.Generated);
    }

    [Fact]
    public void TheNamespaceOfTheConsumerStaysBesideTheOneOfThePackage()
    {
        using var consumer = new Consumer(candidate);
        consumer.WriteApp(ListChainPrograms.Every(5), Strictest);
        consumer.Dotnet("restore", Consumer.App);

        var namespaces = consumer
            .Dotnet("msbuild", Consumer.App, "-getProperty:InterceptorsNamespaces", "-nodeReuse:false")
            .Trim()
            .Split(';', StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("Consumer.Own", namespaces);
        Assert.Contains("Neemle.LinqLite.Generated", namespaces);
    }
}
