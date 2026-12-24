// Reads the real nupkg: no dependency, exactly the three analyzer assemblies, one props file, the repository and
// commit it was built from, and a README licence sentence that agrees with the restored Composer package.
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(PackedPackageCollection))]
public sealed class PackageContentTests(PackedPackage package)
{
    private static readonly string[] Assemblies =
    [
        "analyzers/dotnet/cs/Neemle.CSharpComposer.dll",
        "analyzers/dotnet/cs/Neemle.LinqLite.Emit.dll",
        "analyzers/dotnet/cs/Neemle.LinqLite.Generator.dll",
    ];

    private const string Task = "tasks/netstandard2.0/Neemle.LinqLite.Build.dll";

    [Fact]
    public void TheNuspecDeclaresNoPackageDependency() =>
        Assert.DoesNotContain(package.Nuspec.Descendants(), element => element.Name.LocalName == "dependency");

    [Fact]
    public void TheOnlyAssembliesAreTheAnalyzersAndTheBuildTask()
    {
        var analyzers = package.Names.Where(name => name.StartsWith("analyzers/", StringComparison.Ordinal));
        var assemblies = package.Names.Where(name => name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(Assemblies, analyzers.Order(StringComparer.Ordinal));
        Assert.Equal(Assemblies.Append(Task), assemblies.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ThereIsOnePropsFileAndNoLibOrRefFolder()
    {
        Assert.Single(package.Names, name =>
            name.StartsWith("buildTransitive/", StringComparison.Ordinal)
            && name.EndsWith(".props", StringComparison.Ordinal));
        Assert.DoesNotContain(package.Names, name => name.StartsWith("lib/", StringComparison.Ordinal));
        Assert.DoesNotContain(package.Names, name => name.StartsWith("ref/", StringComparison.Ordinal));
    }

    [Fact]
    public void TheNuspecCarriesTheRepositoryUrlAndTheCommitItWasBuiltFrom()
    {
        var repository = Assert.Single(package.Metadata("repository"));
        var head = ProcessRunner.Capture("git", ["-C", RepoRoot.Find(), "rev-parse", "HEAD"]);

        Assert.True(head.ExitCode == 0, head.Errors);
        Assert.False(string.IsNullOrEmpty((string?)repository.Attribute("url")), "no repository url in the nuspec");
        Assert.Equal(head.Output.Trim(), (string?)repository.Attribute("commit"));
    }

    [Fact]
    public void ThePackedReadmeNamesTheLicenceTheRestoredComposerDeclares()
    {
        var spec = XDocument.Load(Directory.EnumerateFiles(package.ComposerDirectory, "*.nuspec").Single());
        var declared = spec.Root!.Descendants().Single(element => element.Name.LocalName == "license").Value;

        var stated = Regex.Match(package.Text("README.md"), @"Neemle\.CSharpComposer\.dll under the (.+?) licence");

        Assert.True(stated.Success, "the packed README has no statement of the licence of the bundled assembly");
        Assert.Equal(declared, stated.Groups[1].Value);
    }
}
