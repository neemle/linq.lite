using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratedSourceWrapperTests
{
    // Every chain runs twice, so the second run reads the carriers the first one put back.
    private const string Wrappers = """
        var l = new List<int> { 7, 8 };
        for (var round = 0; round < 2; round++)
        {
            Console.WriteLine(string.Join(",", Enumerable.Range(1, 3).Append(5).Prepend(T.F(0)).ToList()));
            Console.WriteLine(string.Join(",", Enumerable.Repeat(4, 3).Concat(a).Concat(l).ToArray()));
            Console.WriteLine(Enumerable.Range(1, 3).Append(5).Contains(5));
            Console.WriteLine(Enumerable.Repeat("x", 2).Append("y").Last());
            Console.WriteLine(Enumerable.Range(1, 3).Select(x => T.F(x)).Append(2).Count());
            Console.WriteLine(Enumerable.Range(1, 3).Select(x => T.F(x)).Concat(a).Count());
            Console.WriteLine(Enumerable.Range(1, 4).Where(x => T.P(x)).Prepend(2).ElementAt(1));
            Console.WriteLine(Enumerable.Range(1, 3).Skip(3).Append(2).Sum());
            Console.WriteLine(Enumerable.Range(1, 3).Take(0).Concat(a).Sum());
            Console.WriteLine(Enumerable.Range(5, 0).Append(2).Count());
        }
        """;

    private const string Operands = """
        var l = new List<int> { 7, 8 };
        int[]? none = null;
        for (var round = 0; round < 2; round++)
        {
            Console.WriteLine(string.Join(",", a.Concat(Enumerable.Range(T.F(1), 3)).ToList()));
            Console.WriteLine(string.Join(",", l.Concat(Enumerable.Repeat(T.F(2), 2)).ToArray()));
            Console.WriteLine(a.Concat(Enumerable.Range(3, 0)).Count());
            Console.WriteLine(new int[0].Concat(Enumerable.Range(3, 2)).Sum());
            Console.WriteLine(Enumerable.Range(1, 3).Concat(Enumerable.Repeat(9, 2)).Sum());
            Console.WriteLine(Enumerable.Range(0, 0).Concat(Enumerable.Repeat(4, 2)).Sum());
            Console.WriteLine(Enumerable.Repeat(1, 2).Concat(Enumerable.Range(3, 2)).Concat(l).Last());
            Console.WriteLine(a.Where(x => T.P(x)).Concat(Enumerable.Range(3, 2)).Contains(4));
            Console.WriteLine(a.Where(x => T.P(x)).Concat(Enumerable.Range(3, 0)).ElementAt(0));
            Console.WriteLine(string.Join(",", a.Select(x => T.F(x)).Concat(Enumerable.Repeat(0, 2)).ToArray()));
            try { a.Concat(Enumerable.Range(T.F(1), -1)).Count(); }
            catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
            try { none!.Concat(Enumerable.Range(T.F(1), 1)).Count(); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
        }
        """;

    [Theory]
    [InlineData(Wrappers)]
    [InlineData(Operands)]
    public void AWrapperOverOrOfAGeneratedSourceAnswersAsSystemLinq(string statements)
    {
        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(3), statements));

        Assert.NotEmpty(result.Output);
    }

    [Theory]
    [InlineData("Range(3, 2)")]
    [InlineData("Repeat(3, 2)")]
    public void TheCallOfAGeneratedOperandIsInterceptedWithItsChain(string operand)
    {
        var statement = "Console.WriteLine(a.Concat(Enumerable." + operand + ").Count());";

        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));

        Assert.Equal(3, Parity.InterceptorCount(result));
    }
}
