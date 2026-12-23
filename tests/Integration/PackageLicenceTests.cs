// Reads the real nupkg: its licence expression, the licence text, the third-party notice and the packed README.
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PackageLicenceTests(PackedPackage package) : IClassFixture<PackedPackage>
{
    private static readonly string[] OwnAssemblies = ["Generator", "Emit"];

    [Fact]
    public void TheNuspecDeclaresTheMitExpressionAndNoLicenceFile()
    {
        var licences = package.Metadata("license").ToList();

        Assert.True(
            licences.Count == 1,
            "the nuspec has " + licences.Count + " license elements, expected exactly one of type expression");
        var licence = licences[0];
        Assert.Equal("expression", (string?)licence.Attribute("type"));
        Assert.Equal("MIT", licence.Value);
    }

    [Fact]
    public void ThePackageRootHoldsTheRepositoryLicenceText()
    {
        var packed = Lf(package.Text("LICENSE"));
        var repository = Lf(File.ReadAllText(Path.Join(RepoRoot.Find(), "LICENSE")));

        Assert.Equal(repository, packed);
        Assert.Contains("Permission is hereby granted, free of charge", packed);
        Assert.Matches(new Regex(@"^Copyright \(c\) \d{4} \S.*$", RegexOptions.Multiline), packed);
    }

    [Fact]
    public void TheNoticeNamesTheBundledComposerAndCarriesItsLicenceText()
    {
        var notice = Lf(package.Text("THIRD-PARTY-NOTICES.txt"));
        var composer = package.ComposerDirectory;
        var spec = ComposerSpec();
        var version = Path.GetFileName(composer.TrimEnd(Path.DirectorySeparatorChar));

        Assert.Contains(Field(spec, "id") + " " + version, notice);
        Assert.Contains(Field(spec, "projectUrl"), notice);
        Assert.Contains(Field(spec, "license"), notice);
        Assert.Contains(Lf(File.ReadAllText(Path.Join(composer, "LICENSE"))).Trim(), notice);
    }

    [Fact]
    public void EveryThirdPartyAssemblyUnderAnalyzersIsNamedInTheNotice()
    {
        var lines = Lf(package.Text("THIRD-PARTY-NOTICES.txt")).Split('\n');
        var thirdParty = package.Names
            .Where(name => name.StartsWith("analyzers/dotnet/cs/", StringComparison.Ordinal))
            .Where(name => name.EndsWith(".dll", StringComparison.Ordinal))
            .Select(name => Path.GetFileNameWithoutExtension(name))
            .Where(name => !OwnAssemblies.Contains(name))
            .ToList();
        var composer = Field(ComposerSpec(), "id");

        var unnamed = thirdParty.Where(name => !lines.Any(line => NamesInNotice(line, name))).ToList();

        Assert.True(thirdParty.Contains(composer), "the nupkg has no analyzers/dotnet/cs/" + composer + ".dll");
        Assert.True(unnamed.Count == 0, "assemblies packed without a notice entry: " + string.Join(", ", unnamed));
    }

    [Fact]
    public void TheIdentityAndTheLayoutAreTheOnesOfTheProject()
    {
        Assert.Equal(package.PackageId, Assert.Single(package.Metadata("id")).Value);
        Assert.Equal(package.PackageVersion, Assert.Single(package.Metadata("version")).Value);
        Assert.DoesNotContain(package.Names, name => name.StartsWith("lib/", StringComparison.Ordinal));
        Assert.DoesNotContain(package.Names, name => name.StartsWith("ref/", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryBuildFileOfTheSourceTreeIsInThePackage()
    {
        var files = Directory.EnumerateFiles(Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive"))
            .Select(file => "buildTransitive/" + Path.GetFileName(file))
            .ToList();

        Assert.NotEmpty(files);
        Assert.Empty(files.Except(package.Names));
    }

    [Fact]
    public void ThePackedReadmeStatesTheLicenceAndPointsToTheFilesOfThePackage()
    {
        var readme = package.Text("README.md");

        Assert.Contains("MIT", readme);
        Assert.Contains("LICENSE", readme);
        Assert.Contains("THIRD-PARTY-NOTICES.txt", readme);
    }

    private static string Lf(string text) => text.Replace("\r\n", "\n");

    private static bool NamesInNotice(string line, string assembly) =>
        line == assembly || line.StartsWith(assembly + " ", StringComparison.Ordinal);

    private XDocument ComposerSpec() =>
        XDocument.Load(Directory.EnumerateFiles(package.ComposerDirectory, "*.nuspec").Single());

    private static string Field(XDocument spec, string name) =>
        spec.Root!.Descendants().First(element => element.Name.LocalName == name).Value;
}
