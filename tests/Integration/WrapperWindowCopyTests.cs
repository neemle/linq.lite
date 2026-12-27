using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray and ToList of Append, Prepend and Concat over Skip and Take: the window is copied as one slice, as the
// reference's CopyTo of it does, with its failure past the end of the source.
public sealed class WrapperWindowCopyTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string Behaviour = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 3, -2, 5 };
        var list = new List<int> { 3, -2, 5 };
        IList<int> listed = new List<int> { 3, -2, 5 };
        List<int> derived = new Derived { 3, -2, 5 };
        object[] covariant = new string[] { "a", "b" };
        int[] empty = { };
        foreach (var skip in new[] { 0, 1, 3, 4, int.MaxValue })
        {
            Row(() => array.Skip(skip).Append(7).ToArray());
            Row(() => array.Skip(skip).Prepend(7).ToArray());
            Row(() => array.Skip(skip).Append(7).Prepend(8).Append(9).ToArray());
            Row(() => array.Skip(skip).Concat(array).ToArray());
            Row(() => array.Skip(skip).Concat(list).Concat(array).ToArray());
            Row(() => list.Skip(skip).Append(7).ToArray());
            Row(() => list.Skip(skip).Prepend(7).Prepend(8).ToArray());
            Row(() => list.Skip(skip).Concat(array).ToArray());
            Row(() => list.Skip(skip).Concat(array).Concat(list).ToArray());
            Row(() => listed.Skip(skip).Append(7).ToArray());
            Row(() => derived.Skip(skip).Append(7).ToArray());
            Row(() => empty.Skip(skip).Append(7).ToArray());

            Listed(() => array.Skip(skip).Append(7).ToList());
            Listed(() => array.Skip(skip).Prepend(7).Prepend(8).ToList());
            Listed(() => array.Skip(skip).Concat(list).ToList());
            Listed(() => array.Skip(skip).Concat(list).Concat(array).ToList());
            Listed(() => list.Skip(skip).Append(7).ToList());
            Listed(() => list.Skip(skip).Append(7).Prepend(8).Append(9).ToList());
            Listed(() => list.Skip(skip).Concat(array).ToList());
            Listed(() => listed.Skip(skip).Prepend(7).ToList());
            Listed(() => derived.Skip(skip).Concat(list).ToList());
        }

        for (var take = 0; take < 5; take++)
        {
            Row(() => array.Take(take).Append(7).ToArray());
            Row(() => list.Skip(1).Take(take).Concat(array).ToArray());
            Listed(() => list.Take(take).Prepend(7).ToList());
        }

        Row(() => array.Take(10..12).Append(1).ToArray());
        Row(() => list.Take(1..2).Append(1).ToArray());
        Console.WriteLine(string.Join(",", covariant.Skip(1).Append("c").ToArray()));
        Console.WriteLine(string.Join(",", covariant.Skip(1).Concat(covariant).ToList()));

        static void Row(Func<int[]> run)
        {
            try { Console.WriteLine(string.Join(",", run())); }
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

        class Derived : List<int>
        {
        }
        """;

    [Fact]
    public void TheWindowThatConcatOfAnEmptyArrayHandsBackAnswersAsSystemLinqDoes()
    {
        var generated = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] array = { 3 };
            var list = new List<int> { 3 };
            int[] two = { 1, 2 };
            var none = Array.Empty<int>();
            foreach (var skip in new[] { 0, 1, 2, int.MaxValue })
            {
                Row(() => array.Skip(skip).Concat(none).ToArray());
                Row(() => list.Skip(skip).Concat(none).ToArray());
                Row(() => array.Take(skip).Concat(none).ToArray());
                Row(() => array.Skip(skip).Concat(none).Concat(two).ToArray());
                Row(() => array.Skip(skip).Concat(two).Concat(none).ToArray());
                Row(() => list.Skip(skip).Concat(none).Append(7).ToArray());
                Row(() => list.Skip(skip).Append(7).Concat(none).ToArray());
                Row(() => array.Skip(skip).Append(7).ToArray());
                Row(() => array.Skip(skip).Concat(two).ToArray());

                Listed(() => array.Skip(skip).Concat(none).ToList());
                Listed(() => list.Skip(skip).Concat(none).ToList());
                Listed(() => array.Skip(skip).Concat(none).Concat(two).ToList());
                Listed(() => array.Skip(skip).Concat(two).Concat(none).ToList());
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
            """);

        Assert.Null(generated.Failure);
    }

    [Fact]
    public void TheWindowUnderAWrapperIsCopiedWithTheResultsAndFailuresOfSystemLinq()
    {
        var generated = Parity.Intercepted(
            Behaviour,
            left:
            [
                "Skip.Append.ToArray RootTypeNotSupported", "Skip.Prepend.ToList RootTypeNotSupported",
                "Take.Append.ToArray LinkOutsideUnitTable", "Take.Append.ToArray LinkOutsideUnitTable",
            ]);

        Assert.Contains(generated.GeneratedSources, text => text.Contains(".CopyTo(slice)", Ordinal));
    }

    [Theory]
    [InlineData("a.Skip(1).Append(7).ToArray()")]
    [InlineData("a.Skip(1).Concat(a).ToArray()")]
    [InlineData("a.Skip(1).Append(7).ToList()")]
    [InlineData("a.Skip(1).Concat(a).Concat(a).ToList()")]
    public void TheWindowUnderAWrapperIsOneSpanCopyForAnExactArrayAndList(string chain)
    {
        foreach (var source in new[] { "int[] a = { 1, 2 };", "var a = new List<int> { 1, 2 };" })
        {
            var usings = "using System.Collections.Generic; using System.Linq; ";
            var program = usings + source + " var made = " + chain + ";";

            var text = string.Concat(Harness.Run(program).GeneratedSources);

            Assert.Contains(".CopyTo(slice)", text, Ordinal);
            Assert.Contains("GetType() == typeof(", text, Ordinal);
            Assert.DoesNotContain(".Add(item)", text, Ordinal);
        }
    }
}
