using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// The list of a Skip or a Take over a T[] or a List<T> is made empty and then set to its count, as System.Linq makes
// it: one to three elements have room for four.
public sealed class WindowListCapacityTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3, 4, 5, 6 };
        var list = new List<int>(array);
        foreach (var skip in new[] { -1, 0, 1, 3, 5, 6, 9 })
        {
            Show(array.Skip(skip).ToList());
            Show(list.Skip(skip).ToList());
            Show(array.Skip(1).Skip(skip).ToList());
            foreach (var take in new[] { 1, 2, 3, 4, 5, 9 })
            {
                Show(array.Skip(skip).Take(take).ToList());
                Show(array.Take(take).Skip(skip).ToList());
                Show(list.Skip(skip).Take(take).ToList());
                Show(list.Take(take).Skip(skip).ToList());
            }
        }

        foreach (var take in new[] { 0, 1, 2, 3, 4, 5, 9 })
        {
            Show(array.Take(take).ToList());
            Show(list.Take(take).ToList());
            Show(array.Take(1..take).ToList());
            Show(list.Take(2..take).ToList());
            Show(array.Take(take).Select(x => x + 1).ToList());
            Show(list.Take(take).Select(x => x + 1).ToList());
            Show(array.Take(take).Append(7).ToList());
            Show(list.Take(take).Prepend(7).ToList());
        }

        static void Show(List<int> values) => Console.WriteLine(string.Join(",", values) + " of " + values.Capacity);
        """;

    private const string EveryLength = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        for (var length = 0; length <= 6; length++)
        {
            int[] array = [.. Enumerable.Range(0, length)];
            var list = new List<int>(array);
            foreach (var count in new[] { -1, 0, 1, 2, 5, int.MaxValue })
            {
                Show(array.Skip(count).ToList());
                Show(array.Take(count).ToList());
                Show(array.Take(count).Skip(1).ToList());
                Show(list.Skip(count).ToList());
                Show(list.Take(count).ToList());
                Show(list.Skip(1).Take(count).ToList());
            }
        }

        static void Show(List<int> made) =>
            Console.WriteLine(made.Capacity + " " + string.Join(",", made));
        """;

    // Concat of an empty array hands the window on, so the list is still the one System.Linq makes of a window.
    private const string BehindAConcatOfNothing = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        var list = new List<int>(array);
        var none = Array.Empty<int>();
        Show(array.Take(2).Concat(none).Take(1).ToList());
        Show(list.Take(2).Concat(none).Take(1).ToList());
        Show(array.Skip(1).Concat(none).Skip(1).ToList());
        Show(list.Skip(1).Concat(none).Skip(1).ToList());
        Show(array.Take(2).Concat(Enumerable.Range(0, 0)).Take(1).ToList());
        Show(array.Take(2).Concat(none).ToList());
        Show(array.Concat(none).Take(2).ToList());
        Show(array.Take(2).Concat(array).Take(1).ToList());

        static void Show(List<int> made) => Console.WriteLine(made.Capacity + " " + string.Join(",", made));
        """;

    [Fact]
    public void AWindowBehindAConcatOfNothingHasTheCapacityOfSystemLinq()
    {
        Parity.Intercepted(BehindAConcatOfNothing);
    }

    [Fact]
    public void AToListOfEveryBareWindowHasTheCapacityOfSystemLinq()
    {
        var run = Harness.Report(EveryLength);

        Parity.AssertIntercepted(Harness.Classic(EveryLength), run.Result);
        Assert.Equal(6, run.Report.Count(entry => entry.Id == ReportDescriptors.InterceptedId));
    }

    // The compact library makes this list by new List<T>(source), which sizes it exactly: a second body.
    [Theory]
    [InlineData("K", RootKind.Array)]
    [InlineData("T", RootKind.List)]
    [InlineData("KT", RootKind.List)]
    public void TheWindowHasASecondBodyForTheSizeOptimisedLibrary(string links, RootKind root)
    {
        var plan = EmitterPlans.Build(links, TerminalKind.ToList) with { Root = root };

        var text = Emitter.Emit(plan).Render();

        Assert.Contains("ToList" + links.Length + "Compact", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheElementsAndTheCapacityAreThoseOfSystemLinq()
    {
        Parity.Intercepted(Program);

        var entries = ReportReader.Chains(Harness.Report(Program).Report);
        string[] windows = ["Skip.ToList", "Take.ToList", "Skip.Take.ToList", "Take.Skip.ToList"];
        Assert.All(windows, chain =>
            Assert.Contains(entries, entry => entry.Chain == chain && entry.Reason.Length == 0));
    }
}
