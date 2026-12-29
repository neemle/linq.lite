using Microsoft.CodeAnalysis;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Two referenced assemblies declare Shared.Row, so no code of the consumer can write that name.
public sealed class AmbiguousNameTests
{
    private const string Consumer = """
        using System;
        using System.Linq;

        var rows = Shared.MakerOfRows.Rows();
        Console.WriteLine(rows.Where(x => x.V > 1).Count());
        Console.WriteLine(rows.Where(x => x.V > 1).ToList().Count);
        Console.WriteLine(rows.Where(x => x.V > 0).Aggregate((left, right) => left.V > right.V ? left : right).V);
        Console.WriteLine(new[] { 1, 2 }.Select(i => Shared.MakerOfRows.One(i)).Where(x => x.V > 1).ToArray().Length);
        """;

    private static readonly MetadataReference[] Libraries = TwoRows();

    [Fact]
    public void AnElementTypeWhoseFullNameIsAmbiguousBuildsWithTheGeneratorOnAsItDoesOff()
    {
        Assert.Empty(Harness.Build(Consumer, generatorsOn: false, Libraries));
        Assert.Empty(Harness.Build(Consumer, generatorsOn: true, Libraries));
    }

    [Fact]
    public void EveryChainOverAnAmbiguouslyNamedTypeIsIntercepted()
    {
        var reported = Harness.Reported(Consumer, Libraries);

        var chains = reported.Where(one => one.Id != ReportDescriptors.SummaryId).ToList();
        Assert.Equal(4, chains.Count);
        Assert.All(chains, one => Assert.Equal(ReportDescriptors.InterceptedId, one.Id));
    }

    private const string Running = """
        using System;
        using System.Linq;

        var array = Shared.MakerOfRows.Rows();
        var list = Shared.MakerOfRows.Listed();
        Try(() => array.Where(x => Seen(x.V) > 1).Count());
        Try(() => array.Where(x => x.V > 1).ToList().Capacity);
        Try(() => list.Where(x => x.V > 0).ToArray().GetType().Name);
        Try(() => array.Select(x => Seen(x.V)).Sum());
        Try(() => list.Skip(0).First(x => x.V > 1).V);
        Try(() => list.Where(x => x.V > 0).Last().V);
        Try(() => array.Where(x => x.V > 0).Single(x => x.V > 1).V);
        Try(() => array.Where(x => x.V > 9).First().V);
        Try(() => array.Where(x => x.V > 0).Aggregate((left, right) => left.V > right.V ? left : right).V);
        Try(() => list.Skip(1).ToDictionary(x => x.V).Count);
        Try(() => list.Where(x => x.V > 1).Contains(list[1]));
        Try(() => new[] { 1, 2 }.Select(i => Shared.MakerOfRows.One(i)).Where(x => x.V > 1).ToArray().Length);

        static int Seen(int value)
        {
            Console.WriteLine("seen " + value);
            return value;
        }

        static void Try<TResult>(Func<TResult> call)
        {
            try { Console.WriteLine(call()); }
            catch (InvalidOperationException thrown) { Console.WriteLine(thrown.GetType().Name); }
        }
        """;

    private const int RunningChains = 12;

    private const string Referenced = """
        <Project>
          <PropertyGroup>
            <DefaultItemExcludes>$(DefaultItemExcludes);first/**;second/**</DefaultItemExcludes>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="first/FirstRows.csproj;second/SecondRows.csproj" />
          </ItemGroup>
        </Project>
        """;

    private const string LibraryProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{TFM}</TargetFramework>
          </PropertyGroup>
        </Project>
        """;

    private const string FirstRows = """
        namespace Shared
        {
            public sealed class Row
            {
                public int V;
            }

            public static class MakerOfRows
            {
                public static Row[] Rows() => new[] { One(1), One(2), One(3) };

                public static System.Collections.Generic.List<Row> Listed() => new(Rows());

                public static Row One(int value) => new Row { V = value };
            }
        }
        """;

    [Fact]
    public void ChainsOverAnAmbiguouslyNamedTypeAnswerAsSystemLinqDoes()
    {
        var library = LibraryProject.Replace("{TFM}", "net" + Environment.Version.Major + ".0");
        var files = new Dictionary<string, string>
        {
            ["Program.cs"] = Running,
            ["Body.props"] = Referenced,
            ["first/FirstRows.csproj"] = library,
            ["first/Row.cs"] = FirstRows,
            ["second/SecondRows.csproj"] = library,
            ["second/Row.cs"] = "namespace Shared { public sealed class Row { } }",
        };

        var result = OffAndOn.Run(files);

        Assert.Equal(
            RunningChains,
            OffAndOn.Lines(result, "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\""));
    }

    private static MetadataReference[] TwoRows()
    {
        var first = Harness.Library(
            """
            namespace Shared
            {
                public sealed class Row
                {
                    public int V;
                }

                public static class MakerOfRows
                {
                    public static Row[] Rows() => new[] { One(1), One(2), One(3) };

                    public static Row One(int value) => new Row { V = value };
                }
            }
            """,
            "FirstRows");
        var second = Harness.Library("namespace Shared { public sealed class Row { } }", "SecondRows");
        return [first, second];
    }
}
