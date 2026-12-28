using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OfTypeArrayTests
{
    [Fact]
    public void OfTypeOverAnArrayOfReferencesOpensTheChainAndAnswersAsSystemLinq()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            object[] mixed = ["a", 1, null!, "bb", 2.5, "ccc", 4];
            object[] covariant = new string[] { "d", null!, "ee" };
            object[] none = [];

            foreach (var items in new[] { mixed, covariant, none })
            {
                T.Write(() => items.OfType<string>().Count());
                T.Write(() => items.OfType<int>().Count());
                T.Write(() => items.OfType<string>().Any());
                T.Write(() => items.OfType<string>().First());
                T.Write(() => items.OfType<int>().FirstOrDefault());
                T.Write(() => items.OfType<string>().Last());
                T.Write(() => string.Join(",", items.OfType<string>().ToArray()));
                T.Write(() => items.OfType<int>().ToList().Capacity);
                T.Write(() => string.Join(",", items.OfType<object>().ToList()));
                T.Write(() => string.Join(",", items.OfType<string>().Where(x => x.Length > 1).ToArray()));
                T.Write(() => items.OfType<int>().Select(x => x * 10).Sum());
                T.Write(() => items.OfType<string>().Skip(1).First());
            }

            var written = new object[] { "a", "b", "c" };
            T.Write(() => string.Join(",", written.OfType<string>()
                .Where(x =>
                {
                    written[2] = 7;
                    return true;
                })
                .ToList()));

            object[] missing = null!;
            T.Write(() => missing.OfType<string>().Count());

            static class T
            {
                public static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (ArgumentNullException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
    }

    [Theory]
    [InlineData("new int[] { 1, 2 }.OfType<int>().Count()")]
    [InlineData("new int[] { 1, 2 }.OfType<object>().Count()")]
    [InlineData("new object[] { 1, 2 }.OfType<int?>().Count()")]
    [InlineData("new object[] { 1, 2 }.Cast<int>().Count()")]
    [InlineData("new int?[] { 1, null }.OfType<int>().Count()")]
    [InlineData("new int?[] { 1, null }.OfType<int?>().Count()")]
    [InlineData("new int?[] { 1, null }.OfType<object>().Count()")]
    public void TheFormsOverAOneDimensionalArrayThatAreNotTestedStayOnSystemLinq(string call)
    {
        Parity.Untouched("using System;\nusing System.Linq;\nConsole.WriteLine(" + call + ");\n");
    }
}
