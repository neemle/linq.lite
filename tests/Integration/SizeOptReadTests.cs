using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// What the size-optimised System.Linq reads of a source twice, or by its enumerator, generated code reads alike.
public sealed class SizeOptReadTests
{
    private const string Chain = "Show(() =>";

    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));

        var rows = new Rows();
        Show(() => rows.Skip(1).ToList());
        Show(() => rows.Take(2).ToArray());
        Show(() => rows.Skip(1).Take(2).First());
        Show(() => rows.Skip(1).FirstOrDefault());
        Show(() => rows.Skip(9).ToList());
        Show(() => rows.Skip(9).ToArray());
        Show(() => rows.Skip(9).FirstOrDefault());
        Show(() => rows.Skip(1).Last());
        Show(() => rows.Skip(1).ElementAt(1));
        Show(() => rows.Skip(1).ElementAtOrDefault(1));
        Show(() => rows.Skip(3).Single());
        Show(() => rows.Skip(1).Contains(8));

        var shrinking = new Rows(4, 2);
        Show(() => shrinking.Skip(1).ToList());
        var cut = new Rows(4, 2);
        Show(() => cut.Skip(1).ToArray());
        var growing = new Rows(2, 4);
        Show(() => growing.Skip(1).ToList());
        var longer = new Rows(2, 4);
        Show(() => longer.Skip(1).ToArray());
        var emptied = new Rows(4, 1);
        Show(() => emptied.Skip(1).First());

        List<int> counted = new Counted { 5, 3, 8, 1 };
        Show(() => counted.Take(1..3).ToList());
        Show(() => counted.Take(1..3).ToArray());
        Show(() => counted.Take(1..3).First());
        Show(() => counted.Take(1..3).Skip(1).ToList());

        var exact = new List<int> { 5, 3, 8, 1 };
        Show(() => exact.Take(1..3).ToList());
        Show(() => exact.Where(x => x > 1).Take(1..3).First());

        var first = new List<int> { 1, 2, 3, 4 };
        Show(() => first.Where(x => Grow(first, x)).Take(1..3).First());
        var firstOr = new List<int> { 1, 2, 3, 4 };
        Show(() => firstOr.Where(x => Grow(firstOr, x)).Take(1..3).FirstOrDefault());
        var at = new List<int> { 1, 2, 3, 4 };
        Show(() => at.Where(x => Grow(at, x)).Take(1..3).ElementAt(1));
        var atOr = new List<int> { 1, 2, 3, 4 };
        Show(() => atOr.Where(x => Grow(atOr, x)).Take(1..3).ElementAtOrDefault(1));
        var any = new List<int> { 1, 2, 3, 4 };
        Show(() => any.Where(x => Grow(any, x)).Take(1..3).Any());
        var last = new List<int> { 1, 2, 3, 4 };
        Show(() => last.Where(x => Grow(last, x)).Take(1..3).Last());

        static bool Grow(List<int> list, int x)
        {
            Notes.Lines.Add("x" + x);
            if (x == 2)
            {
                list.Add(9);
            }

            return true;
        }

        static void Show(Func<object?> chain)
        {
            Notes.Lines.Clear();
            string result;
            try
            {
                result = chain() switch
                {
                    List<int> list => list.Capacity + ":" + string.Join(",", list),
                    int[] array => string.Join(",", array),
                    var other => other + "",
                };
            }
            catch (Exception raised)
            {
                result = raised.GetType().Name + " " + (raised as ArgumentException)?.ParamName;
            }

            Console.WriteLine(result + " after " + string.Join(";", Notes.Lines));
        }

        static class Notes
        {
            public static readonly List<string> Lines = [];
        }

        sealed class Counted : List<int>, ICollection<int>
        {
            int ICollection<int>.Count
            {
                get
                {
                    Notes.Lines.Add("count");
                    return Count;
                }
            }
        }

        sealed class Rows(params int[] counts) : IList<int>
        {
            private readonly int[] items = [5, 3, 8, 1];
            private int asked;

            public int Count
            {
                get
                {
                    Notes.Lines.Add("count");
                    return counts.Length == 0 ? items.Length : counts[asked++ % counts.Length];
                }
            }

            public bool IsReadOnly => true;

            public int this[int index]
            {
                get
                {
                    Notes.Lines.Add("idx" + index);
                    return items[index];
                }
                set => throw new NotSupportedException();
            }

            public IEnumerator<int> GetEnumerator()
            {
                Notes.Lines.Add("enumerator");
                return ((IEnumerable<int>)items).GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public bool Contains(int item) => Array.IndexOf(items, item) >= 0;

            public void CopyTo(int[] array, int index)
            {
                Notes.Lines.Add("copy");
                items.CopyTo(array, index);
            }

            public int IndexOf(int item) => Array.IndexOf(items, item);

            public void Add(int item) => throw new NotSupportedException();

            public void Clear() => throw new NotSupportedException();

            public void Insert(int index, int item) => throw new NotSupportedException();

            public bool Remove(int item) => throw new NotSupportedException();

            public void RemoveAt(int index) => throw new NotSupportedException();
        }
        """;

    [Fact]
    public void EveryReadOfAListOrAUsersListIsTheOneOfTheSizeOptimisedLibrary()
    {
        var on = OffAndOn.Run(Program, "-p:UseSizeOptimizedLinq=true", "-p:LinqLiteQueryRewrite=false");

        Assert.StartsWith("size-optimised True", on.Output, StringComparison.Ordinal);
        var intercepted = BuildDiagnostic.Read(on.ErrorLog)
            .Where(found => found.Id == ReportDescriptors.InterceptedId)
            .Select(found => found.Line)
            .ToHashSet();
        var lines = Program.Split('\n');
        Assert.Empty(lines.Where((line, at) => line.Contains(Chain, StringComparison.Ordinal)
            && !intercepted.Contains(at + 1)));
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public void TheCountOfAGeneratedRootWithAnAddedItemIsCheckedWhereTheLibraryChecksIt(int major, bool checks)
    {
        var plan = EmitterPlans.Build("RA", TerminalKind.Count);

        var text = Emitter.Emit(plan with { Terminal = plan.Terminal with { LinqMajor = major } }).Render();

        Assert.Equal(checks, System.Text.RegularExpressions.Regex.IsMatch(text, @"\bchecked\(\w+\.Length \+ 1\)"));
    }
}
