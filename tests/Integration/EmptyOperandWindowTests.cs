using Xunit;

namespace LinqLite.Integration.Tests;

// Concat of a window and an operand that is an empty array, however it is written, is the window itself.
public sealed class EmptyOperandWindowTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2 };
        var list = new List<int> { 1, 2 };
        int[] empty = Array.Empty<int>();
        IEnumerable<int> hidden = new int[0];
        var none = 0;
        foreach (var skip in new[] { 0, 1, 3, int.MaxValue })
        {
            Row(() => array.Skip(skip).Concat(Enumerable.Range(0, 0)).ToArray());
            Row(() => array.Skip(skip).Concat(Enumerable.Repeat(7, none)).ToArray());
            Row(() => list.Skip(skip).Concat(Enumerable.Range(5, none)).ToArray());
            Row(() => array.Take(skip).Concat(Enumerable.Repeat(7, 0)).ToArray());
            Row(() => array.Skip(skip).Concat(Enumerable.Range(0, 1)).ToArray());
            Row(() => array.Skip(skip).Concat(empty).ToArray());
            Row(() => array.Skip(skip).Concat(array).Concat(Enumerable.Range(0, 0)).ToArray());
            Row(() => array.Skip(skip).Concat(Enumerable.Range(0, 0)).Append(7).ToArray());

            Listed(() => array.Skip(skip).Concat(Enumerable.Repeat(7, 0)).ToList());
            Listed(() => list.Skip(skip).Concat(Enumerable.Range(0, none)).ToList());
            Listed(() => array.Skip(skip).Concat(Enumerable.Range(0, 0)).Concat(Enumerable.Repeat(7, 0)).ToList());
            Listed(() => array.Skip(skip).Concat(Enumerable.Repeat(7, 2)).ToList());
            Listed(() => array.Skip(skip).Concat(hidden).ToList());
            Listed(() => list.Skip(skip).Concat(hidden).ToList());

            Row(() => list.Skip(skip).Concat(empty).ToArray());
            Row(() => list.Take(skip).Concat(empty).ToArray());
            Row(() => array.Skip(skip).Concat(empty).Concat(array).ToArray());
            Row(() => array.Skip(skip).Concat(array).Concat(empty).ToArray());
            Row(() => array.Skip(skip).Concat(empty).Concat(empty).ToArray());
            Row(() => array.Skip(skip).Concat(array).Concat(array).Concat(array).ToArray());
            Row(() => array.Skip(skip).Concat(array).Concat(list).Concat(empty).ToArray());
            Row(() => array.Where(x => x > 0).Skip(skip).Concat(empty).ToArray());
            Listed(() => array.Skip(skip).Concat(empty).ToList());
            Listed(() => list.Skip(skip).Concat(empty).ToList());
            Listed(() => array.Skip(skip).Concat(array).Concat(empty).ToList());
        }

        static void Row(Func<int[]> run)
        {
            try
            {
                var made = run();
                Console.WriteLine(string.Join(",", made) + " " + ReferenceEquals(made, Array.Empty<int>()));
            }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }

        static void Listed(Func<List<int>> run)
        {
            try
            {
                var made = run();
                Console.WriteLine(string.Join(",", made) + " " + made.Count + " " + made.Capacity);
            }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    private const string SkippedAgain = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 3 };
        var list = new List<int> { 3 };
        int[] empty = Array.Empty<int>();
        foreach (var first in new[] { 0, 1, 2 })
        {
            foreach (var second in new[] { -1, 0, 1 })
            {
                Row(() => array.Skip(first).Concat(empty).Skip(second).ToArray());
                Row(() => list.Skip(first).Concat(empty).Skip(second).ToArray());
                Row(() => array.Skip(first).Concat(array).Skip(second).ToArray());
                Row(() => array.Skip(first).Concat(empty).Skip(second).ToList().ToArray());
                Row(() => array.Skip(first).Append(7).Skip(second).ToArray());
                Row(() => array.Skip(first).Concat(empty).Take(second).ToArray());
                Row(() => array.Take(first).Concat(empty).Skip(second).ToArray());
                Row(() => array.Skip(first).Concat(empty).Skip(second).Skip(second).ToArray());
            }
        }

        static void Row(Func<int[]> run)
        {
            try
            {
                Console.WriteLine("[" + string.Join(",", run()) + "]");
            }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    [Fact]
    public void ASkipBehindAConcatOfAnEmptyArrayBehindAWindowAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(SkippedAgain);

    [Theory]
    [InlineData("a.Skip(9).Concat(Enumerable.Range(0, 0)).ToArray()")]
    [InlineData("a.Skip(9).Concat(Enumerable.Repeat(7, 0)).ToArray()")]
    [InlineData("a.Skip(1).Concat(Enumerable.Repeat(7, 0)).ToList()")]
    public void AWindowBeforeAnEmptyGeneratedOperandIsInterceptedAndAnswersAsSystemLinqDoes(string chain) =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([chain]), "Concat");

    [Fact]
    public void EveryEmptyOperandBehindAWindowAnswersAsSystemLinqDoes() => Parity.Intercepted(
        Program, left: ["Skip.Concat.ToList LinkOutsideUnitTable", "Skip.Concat.ToList LinkOutsideUnitTable"]);

    [Theory]
    [InlineData("a.Skip(1).Concat(Array.Empty<int>()).ToArray()", 0)]
    [InlineData("a.Skip(1).Concat(a).ToArray()", 0)]
    [InlineData("a.Skip(1).Concat(a).Concat(a).Concat(a).ToArray()", 1)]
    [InlineData("a.Skip(1).Concat(a).Concat(a).Concat(a).ToList()", 1)]
    public void AChainGoesBackToSystemLinqInOnePlaceAtMost(string chain, int places)
    {
        var generated = Parity.Intercepted(LaterOperatorPrograms.Wrap([chain]));

        var text = string.Concat(generated.GeneratedSources);

        Assert.Equal(places, text.Split("Enumerable.Skip<int>(chain").Length - 1);
    }
}
