using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UpstreamGlueTests
{
    private const string Runtime = "/tree/runtime";

    private const string Folder = Runtime + "/src/libraries/System.Linq/tests";

    private static readonly string[] Cuts =
        ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"];

    [Fact]
    public void ThePlainItemAndTheTwoCommonFoldersAreResolvedToFullPaths()
    {
        var compile = Derive("""
            <Compile Include="WhereTests.cs" />
            <Compile Include="$(CommonTestPath)System\Linq\SkipTakeData.cs" Link="Common\SkipTakeData.cs" />
            <Compile Include="$(CommonPath)System\Text\ValueStringBuilder.cs" />
            <Compile Include="One.cs; Two.cs" />
            """);

        string[] expected =
        [
            Folder + "/WhereTests.cs",
            Runtime + "/src/libraries/Common/tests/System/Linq/SkipTakeData.cs",
            Runtime + "/src/libraries/Common/src/System/Text/ValueStringBuilder.cs",
            Folder + "/One.cs",
            Folder + "/Two.cs",
        ];
        Assert.Equal(expected.Select(Path.GetFullPath), compile.Included);
        Assert.Empty(compile.Skipped);
    }

    [Theory]
    [InlineData("<Compile Include=\"A.cs\" Condition=\"{0}\" />")]
    [InlineData("</ItemGroup><ItemGroup Condition=\"{0}\"><Compile Include=\"A.cs\" />")]
    public void AnItemForTheNetFrameworkIsLeftOutWithoutAWord(string shape)
    {
        var compile = Derive(shape.Replace("{0}", "'$(TargetFrameworkIdentifier)' == '.NETFramework'"));

        Assert.Empty(compile.Included);
        Assert.Empty(compile.Skipped);
    }

    [Theory]
    [InlineData("<Compile Include=\"A.cs\" Condition=\"'$(TargetOS)' == 'browser'\" />", "A.cs")]
    [InlineData("<Compile Include=\"A.cs\" Condition=\"'$(TargetFrameworkIdentifier)' != '.NETFramework'\" />", "A.cs")]
    [InlineData("</ItemGroup><ItemGroup Condition=\"'$(X)' == ''\"><Compile Include=\"A.cs\" />", "A.cs")]
    [InlineData("</ItemGroup><Target><ItemGroup><Compile Include=\"A.cs\" /></ItemGroup></Target><ItemGroup>", "A.cs")]
    [InlineData("<Compile Include=\"$(CoreLibSharedDir)A.cs\" />", "$(CoreLibSharedDir)A.cs")]
    [InlineData("<Compile Include=\"@(Generated)\" />", "@(Generated)")]
    [InlineData("<Compile Remove=\"A.cs\" />", "A.cs")]
    public void AnyOtherConditionOrUnknownPropertyIsSkippedAndNamed(string items, string named)
    {
        var compile = Derive(items);

        Assert.Empty(compile.Included);
        Assert.Equal([named], compile.Skipped);
    }

    [Fact]
    public void ThePathOfAnItemIsWrittenAsXmlText()
    {
        var packages = new UpstreamPackages("1.0.0", "xunit.assert", "2.9.3");

        var project = XDocument.Parse(UpstreamProjects.Tests(packages, ["/a & b/<c>.cs"]));

        var item = project.Descendants("Compile").Single();
        Assert.Equal("/a & b/<c>.cs", (string?)item.Attribute("Include"));
    }

    [Theory]
    [InlineData("release/10.0", "xunit.assert", "2.9.3")]
    [InlineData("release/11.0", "xunit.v3.assert", "3.2.2")]
    [InlineData("main", "xunit.v3.assert", "3.2.2")]
    public void TheGlueHoldsEveryFileOfTheDesign(string branch, string assertion, string version)
    {
        using var workspace = new UpstreamWorkspace();

        workspace.Run(branch);

        string[] own =
        [
            "System.Linq.Tests.csproj", "XUnitExtensions.csproj", "global.json", "nuget.config", "report.globalconfig",
        ];
        var files = Directory.EnumerateFiles(workspace.Glue).Select(Path.GetFileName).Order(StringComparer.Ordinal);
        Assert.Equal([.. Cuts, .. own], files);
        var project = Read(workspace, "System.Linq.Tests.csproj");
        Assert.Equal(version, Version(project, assertion));
        Assert.Equal("2.9.3", Version(project, "xunit.core"));
        Assert.Equal("$(LinqLitePackageVersion)", Version(project, "Neemle.LinqLite"));
        Assert.Equal("$(UpstreamReport)", project.Descendants("ErrorLog").Single().Value);
        Assert.Equal(3, project.Descendants("Compile").Count());
    }

    [Fact]
    public void TheGlueCutsTheInheritanceAndKeepsTheSdkAndTheFeedOfTheRepository()
    {
        using var workspace = new UpstreamWorkspace();
        var sdk = "{\"sdk\":{\"version\":\"11.0.0\",\"rollForward\":\"latestFeature\"}}";
        File.WriteAllText(Path.Join(workspace.Root, "global.json"), sdk);

        workspace.Run("release/10.0");

        Assert.Equal(sdk, File.ReadAllText(Path.Join(workspace.Glue, "global.json")));
        Assert.All(Cuts, name => Assert.False(Read(workspace, name).Root!.HasElements));
        var feed = Read(workspace, "nuget.config").Descendants("add").First();
        Assert.Equal(Path.Join(workspace.Root, "artifacts"), (string?)feed.Attribute("value"));
    }

    private static UpstreamCompile Derive(string items)
    {
        var project = XDocument.Parse($"<Project><ItemGroup>{items}</ItemGroup></Project>");
        return UpstreamCompileList.Derive(project, Folder, Runtime);
    }

    private static XDocument Read(UpstreamWorkspace workspace, string name) =>
        XDocument.Load(Path.Join(workspace.Glue, name));

    private static string? Version(XDocument project, string id) =>
        (string?)project.Descendants("PackageReference").Single(e => (string?)e.Attribute("Include") == id)
            .Attribute("Version");
}
