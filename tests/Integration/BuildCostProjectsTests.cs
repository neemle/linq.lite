using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BuildCostProjectsTests
{
    [Theory]
    [InlineData("Plain")]
    [InlineData("Demo")]
    public void ThePackageOfTheRepositoryIsRestoredFromTheLocalFeedAlone(string name)
    {
        var folder = Directory.CreateTempSubdirectory("linqlite-buildcost-").FullName;
        try
        {
            var project = BuildCostProjects.Write(RepoRoot.Find(), folder, name, "1.2.3");

            var config = XDocument.Load(Path.Join(project, "nuget.config")).Root!;
            var mapped = config.Element("packageSourceMapping")!.Elements("packageSource")
                .SelectMany(source => source.Elements("package").Select(package =>
                    (Source: source.Attribute("key")!.Value, Pattern: package.Attribute("pattern")!.Value)))
                .ToList();
            var feeds = config.Element("packageSources")!.Elements("add")
                .ToDictionary(add => add.Attribute("key")!.Value, add => add.Attribute("value")!.Value);

            // NuGet takes the source of the most specific pattern, so only an exact id keeps a public one out.
            var source = Assert.Single(mapped, pair => pair.Pattern == "Neemle.LinqLite").Source;
            Assert.Equal(Path.Join(RepoRoot.Find(), "artifacts"), feeds[source]);
            Assert.All(feeds.Keys, key => Assert.Contains(mapped, pair => pair.Source == key));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
