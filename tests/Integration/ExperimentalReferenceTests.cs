using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ExperimentalReferenceTests
{
    private const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{TFM}</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    private const string Reference = """
        <Project>
          <ItemGroup Condition="'$(MSBuildProjectName)' == 'Consumer'">
            <ProjectReference Include="{LIBRARY}" />
          </ItemGroup>
        </Project>
        """;

    private const string Program = """
        #pragma warning disable LIB001, CA2252
        Console.WriteLine(new[] { new Lib.Preview() }.Where(x => true).Count());
        #pragma warning restore LIB001, CA2252
        Console.WriteLine(new[] { 1, 2 }.Where(x => true).Count());
        """;

    private const string Experimental = "System.Diagnostics.CodeAnalysis.Experimental(\"LIB001\")";

    private const string Previewing = "System.Runtime.Versioning.RequiresPreviewFeatures";

    [Theory]
    [InlineData("assembly", Experimental)]
    [InlineData("module", Experimental)]
    [InlineData("assembly", Previewing)]
    public void AChainOverATypeOfAnExperimentalReferenceIsIntercepted(string target, string attribute)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-library-").FullName;
        try
        {
            var library = Path.Join(directory, "Lib.csproj");
            var targets = Path.Join(directory, "reference.targets");
            File.WriteAllText(library, Library.Replace("{TFM}", "net" + Environment.Version.Major + ".0"));
            File.WriteAllText(
                Path.Join(directory, "Preview.cs"),
                "[" + target + ": " + attribute + "]\n\n"
                + "namespace Lib;\n\npublic class Preview\n{\n}\n");
            File.WriteAllText(targets, Reference.Replace("{LIBRARY}", library));

            var result = ConsumerBuild.Run(Program, "-p:CustomAfterMicrosoftCommonTargets=" + targets);

            Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
            Assert.Equal(["1", "2"], result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
            var interceptors = result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1);
            Assert.Equal(4, interceptors);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
