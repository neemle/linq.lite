using System.IO;

namespace Neemle.LinqLite.Tools;

// The two projects the costs are measured on, written outside the repository's own build files.
internal static class BuildCostProjects
{
    private const string Plain = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net$(BundledNETCoreAppTargetFrameworkVersion)</TargetFramework>
            <OutputType>Exe</OutputType>
            <ImplicitUsings>enable</ImplicitUsings>
            <RestorePackagesWithLockFile>false</RestorePackagesWithLockFile>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Neemle.LinqLite" />
          </ItemGroup>
        </Project>
        """;

    private const string Program = """
        using System.Linq;

        int[] a = { 1, 2, 3 };
        System.Console.WriteLine(a.Where(x => x > 1).Select(x => x * 2).Sum());
        """;

    // Returns the folder of the project, ready to build: Demo, or Plain with a chain and no query.
    public static string Write(string root, string folder, string name, string version)
    {
        var project = Path.Join(folder, name);
        Directory.CreateDirectory(project);
        if (name == "Demo")
        {
            var demo = Path.Join(root, "samples", "Demo");
            foreach (var file in Directory.GetFiles(demo))
            {
                File.Copy(file, Path.Join(project, Path.GetFileName(file)), true);
            }
        }
        else
        {
            File.WriteAllText(Path.Join(project, name + ".csproj"), Plain);
            File.WriteAllText(Path.Join(project, "Program.cs"), Program);
        }

        Surround(root, project, version);
        return project;
    }

    private static void Surround(string root, string project, string version)
    {
        File.WriteAllText(
            Path.Join(project, "Directory.Build.props"),
            "<Project><PropertyGroup><Nullable>enable</Nullable></PropertyGroup></Project>");
        File.WriteAllText(Path.Join(project, "Directory.Build.targets"), "<Project />");
        File.WriteAllText(
            Path.Join(project, "Directory.Packages.props"),
            "<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>"
            + "</PropertyGroup><ItemGroup><PackageVersion Include=\"Neemle.LinqLite\" Version=\"" + version
            + "\" /></ItemGroup></Project>");
        File.WriteAllText(
            Path.Join(project, "nuget.config"),
            "<configuration><packageSources><clear /><add key=\"feed\" value=\"" + Path.Join(root, "artifacts")
            + "\" /><add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\" /></packageSources>"
            + "</configuration>");
        File.Copy(Path.Join(root, "global.json"), Path.Join(project, "global.json"), true);
    }
}
