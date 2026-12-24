using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamProjects
{
    public const string TestsFile = "System.Linq.Tests.csproj";

    public const string ExtensionsFile = "XUnitExtensions.csproj";

    public const string ConfigFile = "report.globalconfig";

    public const string Config = """
        is_global = true
        dotnet_diagnostic.LQL0001.severity = suggestion
        dotnet_diagnostic.LQL0002.severity = suggestion
        dotnet_diagnostic.LQL0003.severity = suggestion

        """;

    private const string Common = """
            <TargetFramework>net$(BundledNETCoreAppTargetFrameworkVersion)</TargetFramework>
            <LangVersion>preview</LangVersion>
            <ImplicitUsings>disable</ImplicitUsings>
            <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
            <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
            <EnableDefaultItems>false</EnableDefaultItems>
            <IsPackable>false</IsPackable>
            <NoWarn>$(NoWarn);CS8500;CS8969</NoWarn>
        """;

    public static string Tests(UpstreamPackages packages, IEnumerable<string> compile)
    {
        return $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
            {{Common}}
                <RootNamespace>System.Linq.Tests</RootNamespace>
                <Nullable>annotations</Nullable>
                <IsTestProject>true</IsTestProject>
                <GenerateProgramFile>true</GenerateProgramFile>
              </PropertyGroup>
              <PropertyGroup Condition="'$(UpstreamReport)' != ''">
                <ErrorLog>$(UpstreamReport)</ErrorLog>
                <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
                <UpstreamOutput>$([System.IO.Path]::GetDirectoryName('$(UpstreamReport)'))</UpstreamOutput>
                <CompilerGeneratedFilesOutputPath>$(UpstreamOutput)/gen</CompilerGeneratedFilesOutputPath>
              </PropertyGroup>
              <ItemGroup>
                <GlobalAnalyzerConfigFiles Include="{{ConfigFile}}" />
                <ProjectReference Include="{{ExtensionsFile}}" />
                <PackageReference Include="Neemle.LinqLite" Version="$(LinqLitePackageVersion)" />
                <PackageReference Include="Microsoft.NET.Test.Sdk" Version="{{packages.TestSdk}}" />
                <PackageReference Include="xunit.core" Version="{{UpstreamPackages.Engine}}" />
                <PackageReference Include="{{packages.AssertId}}" Version="{{packages.Assert}}" />
                <PackageReference Include="xunit.runner.visualstudio" Version="{{UpstreamPackages.Runner}}" />
              </ItemGroup>
              <ItemGroup>
            {{Items(compile)}}
              </ItemGroup>
            </Project>

            """;
    }

    public static string Extensions(string arcade)
    {
        var shared = Path.Join(arcade, "src/Microsoft.DotNet.XUnitExtensions.Shared/**/*.cs");
        return $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
            {{Common}}
                <AssemblyName>Microsoft.DotNet.XUnitExtensions</AssemblyName>
                <Nullable>disable</Nullable>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="xunit.extensibility.core" Version="{{UpstreamPackages.Engine}}" />
                <PackageReference Include="xunit.extensibility.execution" Version="{{UpstreamPackages.Engine}}" />
              </ItemGroup>
              <ItemGroup>
            {{Items([shared])}}
              </ItemGroup>
            </Project>

            """;
    }

    public static string Feeds(string artifacts)
    {
        var feed = new XElement("add", new XAttribute("key", "feed"), new XAttribute("value", artifacts));
        return $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                {feed}
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
              <packageSourceMapping>
                <clear />
                <packageSource key="feed">
                  <package pattern="Neemle.LinqLite" />
                </packageSource>
                <packageSource key="nuget.org">
                  <package pattern="*" />
                </packageSource>
              </packageSourceMapping>
            </configuration>

            """;
    }

    private static string Items(IEnumerable<string> paths)
    {
        var items = paths.Select(path => "    " + new XElement("Compile", new XAttribute("Include", path)));
        return string.Join('\n', items);
    }
}
