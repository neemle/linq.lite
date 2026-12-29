// A class library that references the package, under an application that does not.
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class LibraryConsumerTests(Candidate candidate)
{
    private const string ToLibrary = "<ProjectReference Include=\"../lib/Lib.csproj\" />";

    // How the reference flows to the application, as observed: a hand-written one hands it the build properties and
    // the generator, so its own chains are intercepted too; the one `dotnet add package` writes for a development
    // dependency (PrivateAssets all) hands it neither.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheReferenceFlowsAsItIsWrittenAndTheApplicationPrintsTheSame(bool added, bool flows)
    {
        void Write(Consumer consumer) => WriteBoth(consumer, added, string.Empty);

        var library = OffAndOn.Run(candidate, Write, Consumer.Library);
        var application = OffAndOn.Once(candidate, Write, Consumer.App);
        var namespaces = ApplicationNamespaces(Write);

        Console.WriteLine("reference flow (" + (added ? "dotnet add package" : "hand-written") + "): library "
            + library.Generated + " generated, application " + application.Generated
            + " generated, application InterceptorsNamespaces '" + namespaces + "'");
        Assert.NotEqual(0, library.Generated);
        Assert.Equal(flows, application.Generated > 0);
        Assert.Equal(flows, namespaces.Contains("Neemle.LinqLite.Generated", StringComparison.Ordinal));
    }

    [Fact]
    public void AnAotCompatibleLibraryBuildsWithNoTrimOrAotWarning()
    {
        void Write(Consumer consumer) => WriteBoth(consumer, false, "<IsAotCompatible>true</IsAotCompatible>");

        var library = OffAndOn.Run(candidate, Write, Consumer.Library);

        Assert.NotEqual(0, library.Generated);
    }

    private void WriteBoth(Consumer consumer, bool added, string properties)
    {
        consumer.WriteProject(Consumer.Library, properties, added ? string.Empty : consumer.Reference);
        consumer.Write("lib/Shared.cs", ListChainPrograms.Library(5));
        consumer.WriteProject(Consumer.App, "<OutputType>Exe</OutputType>", ToLibrary);
        consumer.Write("app/Program.cs", ListChainPrograms.Caller("WhereSelectSum", 3));
        if (added)
        {
            consumer.Dotnet("add", Consumer.Library, "package", candidate.Id, "--version", candidate.Version);
        }
    }

    private string ApplicationNamespaces(Action<Consumer> write)
    {
        using var consumer = new Consumer(candidate);
        write(consumer);
        consumer.Dotnet("restore", Consumer.App);
        return consumer.Dotnet("msbuild", Consumer.App, "-getProperty:InterceptorsNamespaces", "-nodeReuse:false")
            .Trim();
    }
}
