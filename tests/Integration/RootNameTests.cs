using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootNameTests
{
    private const string Usings = "using System;\nusing System.Linq;\n";

    private const string Program = "int[] a = [1];\nConsole.WriteLine(a.Take(1).Count());\nOther.Run();\n";

    private const string Refused = "Refused [ReservedNameTaken]";

    private const string Calling = "static class Other { public static void Run() => Neemle.WriteLine(1); }\n";

    private const string Elsewhere = """
        namespace Elsewhere
        {
            static class Neemle
            {
                public static void WriteLine(int value) => System.Console.WriteLine(value);
            }

            static class Holder
            {
                public static string Neemle => "1";

                public static class Nested
                {
                    public static class Neemle
                    {
                        public static void WriteLine(int value) => System.Console.WriteLine(value);
                    }
                }
            }
        }
        """;

    [Theory]
    [InlineData("Other.cs", "using Neemle = System.Console;\n" + Calling, "")]
    [InlineData("Other.cs", "global using Neemle = System.Console;\n" + Calling, "")]
    [InlineData("Program.cs", Calling, "using Neemle = System.Console;\n")]
    public void AnAliasNamedAsTheRootOfTheGeneratedNamespaceKeepsTheChainOnSystemLinq(
        string holder,
        string text,
        string header)
    {
        var files = new Dictionary<string, string> { ["Program.cs"] = header + Program };
        files[holder] = files.GetValueOrDefault(holder, string.Empty) + text;

        var result = OffAndOn.Run(files);

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(1, OffAndOn.Lines(result, Refused));
    }

    [Fact]
    public void AGlobalAliasDeclaredInAFileThatDoesNotUseItKeepsTheChainOnSystemLinq()
    {
        var result = OffAndOn.Run(new Dictionary<string, string>
        {
            ["Program.cs"] = Program,
            ["Aliases.cs"] = "global using Neemle = System.Console;\n",
            ["Other.cs"] = Calling,
        });

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(1, OffAndOn.Lines(result, Refused));
    }

    [Theory]
    [InlineData("using Elsewhere;\n" + Calling)]
    [InlineData("global using Elsewhere;\n" + Calling)]
    [InlineData("using static Elsewhere.Holder.Nested;\n" + Calling)]
    [InlineData("using static Elsewhere.Holder;\n"
        + "static class Other { public static void Run() => System.Console.WriteLine(Neemle.Length); }\n")]
    public void AnImportedNameThatTheGeneratedNamespaceWouldHideKeepsTheChainOnSystemLinq(string other)
    {
        var result = Run(other + Elsewhere);

        Assert.Empty(result.GeneratedSources);
    }

    [Theory]
    [InlineData("""
        static class Other { public static void Run() => Block.Inner.Run(); }
        namespace Block
        {
            using Neemle = System.Console;
            static class Inner { public static void Run() => Neemle.WriteLine(1); }
        }
        """)]
    [InlineData("""
        using Generic;
        static class Other { public static void Run() => Neemle<int>.WriteLine(1); }
        namespace Generic
        {
            static class Neemle<T> { public static void WriteLine(T value) => System.Console.WriteLine(value); }
        }
        """)]
    [InlineData("static class Other { public static void Run() => Elsewhere.Neemle.WriteLine(1); }\n")]
    [InlineData("static class Other { public static void Run() { var Neemle = 1; Console.WriteLine(Neemle); } }\n")]
    public void ANameThatTheGeneratedNamespaceDoesNotHideLeavesTheChainIntercepted(string other)
    {
        var result = Run("using System;\n" + other + "\n" + Elsewhere);

        Assert.NotEmpty(result.GeneratedSources);
    }

    [Fact]
    public void TheAnswerIsMadeAnewForACompilationWithoutTheAlias()
    {
        var aliased = Harness.Compiled([Usings + Program, "using Neemle = System.Console;\n" + Calling]).Output;
        var without = aliased.RemoveSyntaxTrees(aliased.SyntaxTrees.Last());

        Assert.True(ReservedNames.Taken(aliased, TestContext.Current.CancellationToken));
        Assert.False(ReservedNames.Taken(without, TestContext.Current.CancellationToken));
    }

    private static HarnessResult Run(string other)
    {
        var result = Harness.Run([Usings + Program, other]);

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        Assert.Equal(["1", "1"], result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        return result;
    }
}
