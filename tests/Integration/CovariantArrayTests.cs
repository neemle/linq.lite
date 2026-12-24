using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CovariantArrayTests
{
    [Theory]
    [InlineData("string", "object", "\"a\"", "\"b\"")]
    [InlineData("string", "IEnumerable<char>", "\"ab\"", "\"\"")]
    [InlineData("string", "IComparable", "\"b\"", "\"a\"")]
    [InlineData("string[]", "object[]", "new[] { \"a\" }", "new string[0]")]
    [InlineData("string[]", "IEnumerable<object>", "new[] { \"a\" }", "new string[0]")]
    [InlineData("List<int>", "System.Collections.IEnumerable", "new() { 1 }", "new()")]
    public void AnArrayReadAsAnArrayOfAWiderElementIsInterceptedInEveryTerminal(
        string narrow,
        string wide,
        string first,
        string second) =>
        ContinuedTerminalRun.Intercepted(
            ElementShapePrograms.Covariant(narrow, wide, first, second), ElementShapePrograms.CovariantChains);

    [Fact]
    public void AGenericArrayReadAsItsBaseOrAsAnotherTypeParameterIsIntercepted()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Run.Based(new[] { new Derived { V = 1 }, new Derived { V = 2 } });
            Run.Wider<object, string>(new[] { "a", "bb" }, x => x is "bb");
            Run.Wider<Base, Derived>(new[] { new Derived { V = 3 } }, x => x.V > 2);

            static class Run
            {
                public static void Based<T>(T[] a) where T : Base
                {
                    Console.WriteLine(a.Where<Base>(x => x.V > 1).Count());
                    Console.WriteLine(a.Select<Base, int>(x => x.V).Sum());
                    Console.WriteLine(a.Skip<Base>(1).ToArray().GetType());
                }

                public static void Wider<T, TNarrow>(TNarrow[] a, Func<T, bool> keep) where TNarrow : class, T
                {
                    Console.WriteLine(a.Where<T>(keep).ToArray().GetType());
                    Console.WriteLine(a.Where<T>(keep).ToList().Count);
                    Console.WriteLine(a.Select<T, (T, int)>(x => (x, 1)).Last());
                }
            }

            class Base
            {
                public int V { get; init; }
            }

            sealed class Derived : Base;
            """;

        ContinuedTerminalRun.Intercepted(
            source, "Where.Count", "Select.Sum", "Skip.ToArray", "Where.ToArray", "Where.ToList", "Select.Last");
    }

    [Theory]
    [InlineData("a.Where(s => s != null).Count<object>()")]
    [InlineData("a.Where(s => s != null).Where<object>(o => true).Count()")]
    [InlineData("new List<string>(a).Where<object>(o => true).Count()")]
    public void AWiderReadBehindALinkOrOverAListStaysOnSystemLinq(string expression)
    {
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + "string[] a = { \"x\", \"yy\" };\nConsole.WriteLine(" + expression + ");\n";

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.RefusedId, chain.Id);
        Assert.Equal("LinkOutsideUnitTable", chain.Reason);
        Parity.Untouched(source);
    }
}
