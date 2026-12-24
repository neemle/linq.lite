using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerShapeTests
{
    private const string Unnameable = """
        extern alias Other;

        #pragma warning disable CS8305, CS0618
        System.Console.WriteLine(new[] { new Tried() }.Where(x => true).Count());
        System.Console.WriteLine(new[] { new Gone() }.Where(x => true).Count());
        #pragma warning restore CS8305, CS0618
        System.Console.WriteLine(new[] { new Other::Lib.Item() }.Where(x => x.Value == 0).Count());
        System.Console.WriteLine(Other::Lib.Source.All().Where(x => x.Value == 0).ToArray().Length);
        System.Console.WriteLine(new[] { 1, 2 }.Where(x => x > 1).Count());

        #pragma warning disable CS8714
        System.Collections.Generic.Dictionary<string?, int>[] maps = [new()];
        System.Console.WriteLine(maps.Where(x => x.Count == 0).ToArray().Length);
        System.Console.WriteLine(maps.Select(x => x).Where(x => x.Count == 0).ToList().Count);
        #pragma warning restore CS8714

        [Windows.Foundation.Metadata.Experimental]
        class Tried
        {
        }

        [Windows.Foundation.Metadata.Deprecated("old", Windows.Foundation.Metadata.DeprecationType.Deprecate, 1u)]
        class Gone
        {
        }

        namespace Windows.Foundation.Metadata
        {
            public sealed class ExperimentalAttribute : System.Attribute
            {
            }

            public enum DeprecationType
            {
                Deprecate,
            }

            public sealed class DeprecatedAttribute(string message, DeprecationType type, uint version)
                : System.Attribute
            {
                public string Text => message + type + version;
            }
        }
        """;

    private const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{TFM}</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    private const string Aliased = """
        <Project>
          <PropertyGroup>
            <DefaultItemExcludes>$(DefaultItemExcludes);lib/**</DefaultItemExcludes>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="lib/Lib.csproj" Aliases="Other" />
          </ItemGroup>
        </Project>
        """;

    private const string Items = """
        namespace Lib;

        public class Item
        {
            public int Value;
        }

        public static class Source
        {
            public static Item[] All() => [new Item()];
        }
        """;

    private const string Twin = """
        file static class Init
        {
            [System.Runtime.CompilerServices.ModuleInitializer]
            internal static void Run() => Total.Value += new[] { 1, 2, 3 }.Where(x => x > 1).Count();
        }
        """;

    private const string Own = """
        System.Console.WriteLine(Total.Value);
        System.Console.WriteLine(new[] { 1, 2 }.Where(x => x > 1).Count());

        static class Total
        {
            public static int Value;
        }
        """;

    private const string Replaced = """
        <Project>
          <PropertyGroup>
            <InterceptorsNamespaces>Own.Generated</InterceptorsNamespaces>
          </PropertyGroup>
        </Project>
        """;

    private const string Lowered = """
        int[] a = new[] { 1, 2, 3, 4 };
        System.Console.WriteLine(a.Where(x => x > 1).Count());
        System.Console.WriteLine(a.Select(x => x * 2).Where(x => x > 2).Sum());
        System.Console.WriteLine(a.Where(x => x > 1).ToArray().Length);
        System.Console.WriteLine(a.Select(x => x + 1).Where(x => x > 2).ToList().Count);
        """;

    private static readonly string Intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";

    [Fact]
    public void ElementTypesTheFileCannotNameAreCarriedOrStayOnSystemLinqAndSuppressedNullabilityStaysSuppressed()
    {
        var files = new Dictionary<string, string>
        {
            ["Program.cs"] = Unnameable,
            ["Body.props"] = Aliased,
            ["lib/Lib.csproj"] = Library.Replace("{TFM}", "net" + Environment.Version.Major + ".0"),
            ["lib/Item.cs"] = Items,
        };

        var result = OffAndOn.Run(files);

        Assert.Equal(2, OffAndOn.Lines(result, "Refused [TypeNotNameable]"));
        Assert.Equal(5, OffAndOn.Lines(result, Intercepted));
    }

    [Fact]
    public void IdenticalSourceFilesAndAReplacedInterceptorsNamespaceStillBuild()
    {
        var files = new Dictionary<string, string>
        {
            ["Program.cs"] = Own,
            ["Body.props"] = Replaced,
            ["first/Init.cs"] = Twin,
            ["second/Init.cs"] = Twin,
        };

        var result = OffAndOn.Run(files);

        Assert.Equal(2, OffAndOn.Lines(result, "Refused [LocationNotInterceptable]"));
        Assert.Equal(1, OffAndOn.Lines(result, Intercepted));
    }

    [Theory]
    [InlineData("11", 2)]
    [InlineData("10", 0)]
    public void AnOlderLanguageVersionKeepsOnSystemLinqWhatItCannotCompile(string version, int intercepted)
    {
        var result = OffAndOn.Run(Lowered, "-p:LangVersion=" + version);

        Assert.Equal(intercepted, OffAndOn.Lines(result, Intercepted));
        Assert.Equal(4 - intercepted, OffAndOn.Lines(result, "Refused [LanguageVersionNotSupported]"));
    }
}
