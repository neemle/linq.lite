using System.Security.Cryptography;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class CentralPackageConsumerTests(Candidate candidate)
{
    private const string Versions = """
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>
          <ItemGroup>
            <PackageVersion Include="{ID}" Version="[{VERSION}]" />
          </ItemGroup>
        </Project>
        """;

    [Fact]
    public void ACentrallyManagedConsumerRestoresLockedTwiceAndPrintsTheSame()
    {
        var result = OffAndOn.Run(candidate, Restored, Consumer.App);

        Assert.NotEqual(0, result.Generated);
    }

    private void Restored(Consumer consumer)
    {
        consumer.Write("Directory.Packages.props",
            Versions.Replace("{ID}", candidate.Id).Replace("{VERSION}", candidate.Version));
        consumer.WriteProject(Consumer.App,
            "<OutputType>Exe</OutputType><RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>",
            "<PackageReference Include=\"" + candidate.Id + "\" />");
        consumer.Write("app/Program.cs", ListChainPrograms.Every(5));
        consumer.Dotnet("restore", Consumer.App);
        var file = Path.Join(consumer.Root, "app", "packages.lock.json");
        var locked = File.ReadAllText(file);
        consumer.Dotnet("restore", Consumer.App, "--locked-mode", "--force");
        consumer.Dotnet("restore", Consumer.App, "--locked-mode", "--force");

        Assert.Equal(locked, File.ReadAllText(file));
        Assert.Contains(Convert.ToBase64String(SHA512.HashData(File.ReadAllBytes(candidate.FileName))), locked,
            StringComparison.Ordinal);
    }
}
