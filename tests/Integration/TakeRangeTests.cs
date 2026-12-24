using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TakeRangeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Runtime = """

        static class T
        {
            public static void Run(string label, Func<object?> go)
            {
                try { Console.WriteLine(label + " = " + Show(go())); }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().FullName + " " + (e as ArgumentException)?.ParamName);
                }
            }

            private static string Show(object? value) => value is IEnumerable<int> items
                ? value.GetType().Name + " [" + string.Join(",", items) + "]"
                : value + string.Empty;
        }
        """;

    public static TheoryData<TerminalKind> Terminals => [.. Enum.GetValues<TerminalKind>()];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ARangeAtTheEndOfACountedSourceGivesWhatSystemLinqGivesForEveryPairOfIndexes(TerminalKind kind) =>
        AssertSameForEveryRange(kind, RangePrograms.Alone);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ALinkAfterARangeRunsItsLambdasAsSystemLinqDoesForEveryPairOfIndexes(TerminalKind kind) =>
        AssertSameForEveryRange(kind, RangePrograms.Followed);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ARangeOverASourceWithoutACountReadsItAsSystemLinqDoesForEveryPairOfIndexes(TerminalKind kind) =>
        AssertSameForEveryRange(kind, RangePrograms.Uncounted);

    private static void AssertSameForEveryRange(TerminalKind kind, string[] chains)
    {
        var result = Parity.Intercepted(RangePrograms.Source(kind, chains));

        var runs = result.Output.Split('\n').Length;
        Assert.True(runs > 1000, "the program printed " + runs + " lines");
        Assert.Equal(RangePrograms.Interceptors(kind, chains), Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("a.Take(1..3).Sum()")]
    [InlineData("a.Take(..).Sum()")]
    [InlineData("a.Take(2..).Sum()")]
    [InlineData("a.Take(..2).Sum()")]
    [InlineData("a.Take(^2..).Sum()")]
    [InlineData("a.Take(..^1).Sum()")]
    [InlineData("a.Take(Range.All).Sum()")]
    [InlineData("a.Take(Range.StartAt(^3)).Sum()")]
    [InlineData("a.Take(new Range(1, ^1)).Sum()")]
    [InlineData("a.Take(range).Sum()")]
    [InlineData("a.Take(range: held).Sum()")]
    [InlineData("a.Take(default(Range)).Sum()")]
    [InlineData("a.Take(Asked()).Sum()")]
    public void TheOverloadIsBoundByItsParameterWhateverTheArgumentIsWrittenAs(string chain)
    {
        var program = Header + "int[] a = [3, 1, 4, 1, 5];\nvar range = 1..^1;\nRange held = ^3..;\nvar asked = 0;\n"
            + "Console.WriteLine(" + chain + ");\nConsole.WriteLine(asked);\n"
            + "_ = new Func<Range>(Asked);\nRange Asked() { asked++; return ^2..; }\n";

        var result = Parity.Intercepted(program);

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ANullSourceAndAnIndexBelowZeroRaiseAtTheLinkAsSystemLinqDoes()
    {
        const string Program = """
            int[] array = null!;
            List<int> list = null!;
            int[] held = [1, 2, 3];
            var below = -1;
            T.Run("array", () => array.Take(^1..).Count());
            T.Run("list", () => list.Take(1..2).Sum());
            T.Run("empty range of a null", () => array.Take(2..1).ToList());
            T.Run("below zero", () => held.Take(below..2).ToArray());
            T.Run("null predicate", () => held.Take(..^1).Where((Func<int, bool>)null!).Count());
            T.Run("null predicate of an empty range", () => held.Take(^0..).Where((Func<int, bool>)null!).Count());
            T.Run("null terminal", () => held.Take(..^1).First((Func<int, bool>)null!));
            """;

        var result = Parity.Intercepted(Header + Program + Runtime);

        Assert.Contains("array ! System.ArgumentNullException source", result.Output, StringComparison.Ordinal);
        Assert.Contains("below zero ! System.ArgumentOutOfRangeException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AListThatALambdaChangesIsReadAsSystemLinqReadsItUnderARangeFromEitherEnd()
    {
        const string Program = """
            foreach (var range in new[] { 1..3, 1..9, ^3.., 1..^1, ..^0, ^9..^1 })
            {
                T.Run("grown " + range, () => { var list = L(); return list.Take(range)
                    .Where(x => { list.Add(x); return true; }).Count(); });
                T.Run("cut " + range, () => { var list = L(); return list.Take(range)
                    .Where(x => { list.RemoveAt(list.Count - 1); return true; }).ToList(); });
                T.Run("cleared by a select " + range, () => { var list = L(); return list
                    .Select(x => { list.Clear(); return x; }).Take(range).Sum(); });
                T.Run("replaced " + range, () => { var list = L(); return list.Skip(1).Take(range)
                    .Aggregate((total, x) => { list[^1] = 9; return total * 10 + x; }); });
            }

            static List<int> L() => [3, 1, 4, 1, 5, 2];
            """;

        Parity.Intercepted(Header + Program + Runtime);
    }

    [Fact]
    public void AListThatALambdaChangesFailsWhereSystemLinqFailsUnderARangeOverAWhere()
    {
        const string Program = """
            foreach (var range in new[] { 1..3, ^3.., 1..^1, ..^0, ..^2, ^9..^1 })
            {
                T.Run("before " + range, () => { var list = L(); return list
                    .Where(x => { list.Add(x); return true; }).Take(range).Count(); });
                T.Run("before, at the last " + range, () => { var list = L(); return list
                    .Where(x => { if (x == 2) list.Clear(); return true; }).Take(range).Sum(); });
                T.Run("after " + range, () => { var list = L(); return list.Where(x => x > 0).Take(range)
                    .Select(x => { list.Add(x); return x; }).ToList(); });
                T.Run("in the terminal " + range, () => { var list = L(); return list.Where(x => x > 0).Take(range)
                    .Aggregate((total, x) => { list.Clear(); return total * 10 + x; }); });
            }

            static List<int> L() => [3, 1, 4, 1, 5, 2];
            """;

        Parity.Intercepted(Header + Program + Runtime);
    }

    [Fact]
    public void ACallInsideALambdaOfItsOwnRangeAndALargeOneBetweenSmallOnesGiveWhatSystemLinqGives()
    {
        const string Program = """
            var large = new int[5000];
            for (var at = 0; at < large.Length; at++) large[at] = at % 97;
            foreach (var kept in new[] { 3, 4000, 5, 1024, 1025, 2 })
            {
                T.Run("last " + kept, () => large.Where(x => x > 1).Take(^kept..).Sum());
                T.Run("but last " + kept, () => large.Where(x => x > 1).Take(..^kept).Sum());
            }

            T.Run("nested", () => Nested([3, 1, 4, 1, 5, 9, 2, 6], 3));

            static int Nested(int[] a, int depth) => depth == 0
                ? 1
                : a.Where(x => x + Nested(a, depth - 1) % 2 > 1).Take(^3..^1)
                    .Select(x => x + Nested(a, depth - 1)).Sum();
            """;

        Parity.Intercepted(Header + Program + Runtime);
    }

    [Fact]
    public void NoElementStaysAliveAfterAResultARaiseOrALambdaThatThrows()
    {
        const string Program = """
            for (var round = 0; round < 3; round++)
            {
                foreach (var (name, run) in Kept.Cases) Kept.Report(name, Kept.Run(run));
            }

            sealed record Box(int Number);

            static class Kept
            {
                public static readonly (string, Func<Box[], object>)[] Cases =
                [
                    ("last", a => a.Where(x => x.Number > 0).Take(^2..).Last().Number),
                    ("first of the last", a => a.Where(x => x.Number > 0).Take(^3..).First().Number),
                    ("but last", a => a.Where(x => x.Number > 0).Take(..^2).Count()),
                    ("first but last", a => a.Where(x => x.Number > 0).Take(1..^1).First().Number),
                    ("raise", a => a.Where(x => x.Number > 0).Take(9..^1).First().Number),
                    ("source throws", a => a.Where(x => x.Number < 5 || Throw()).Take(^3..).Count()),
                    ("source throws while held", a => a.Where(x => x.Number < 5 || Throw()).Take(..^3).Count()),
                    ("terminal throws", a => a.Where(x => x.Number > 0).Take(^3..).Count(x => Throw())),
                    ("terminal throws while held", a => a.Where(x => x.Number > 0).Take(..^3).Any(x => Throw())),
                    ("two", a => a.Where(x => x.Number > 0).Take(..^1).Take(^2..).Count()),
                    ("collected", a => a.Where(x => x.Number > 0).Take(1..^1).ToArray().Length),
                ];

                [MethodImpl(MethodImplOptions.NoInlining)]
                public static WeakReference[] Run(Func<Box[], object> run)
                {
                    Box[] source = [new(1), new(2), new(3), new(4), new(5), new(6)];
                    try { Console.WriteLine(run(source)); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                    return Array.ConvertAll(source, box => new WeakReference(box));
                }

                public static void Report(string name, WeakReference[] boxes)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    Console.WriteLine(name + " kept " + Array.Exists(boxes, box => box.IsAlive));
                }

                private static bool Throw() => throw new NotSupportedException("lambda");
            }
            """;

        var result = Parity.Intercepted("using System.Runtime.CompilerServices;\n" + Header + Program);

        Assert.DoesNotContain("kept True", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AListSubclassIsCountedWhereSystemLinqCountsIt()
    {
        const string Program = """
            var list = new Short { 3, 1, 4, 1, 5 };
            foreach (var range in new[] { 1..3, ^2.., 1..^1, ..^4 })
            {
                T.Run("root " + range, () => ((List<int>)list).Take(range).ToArray());
                T.Run("select " + range, () => ((List<int>)list).Select(x => x + 1).Take(range).ToArray());
                T.Run("dead skip " + range, () => ((List<int>)list).Select(x => x + 1).Skip(0).Take(range).ToList());
                T.Run("skip " + range, () => ((List<int>)list).Select(x => x + 1).Skip(1).Take(range).Sum());
                T.Run("take " + range, () => ((List<int>)list).Select(x => x + 1).Take(4).Take(range).Last());
            }

            """;
        const string Short = """

            sealed class Short : List<int>, ICollection<int>
            {
                int ICollection<int>.Count => 3;
            }
            """;

        Parity.Intercepted(Header + Program + Runtime + Short);
    }

    [Fact]
    public void ReferenceAndNullableElementsKeepTheirTypesUnderARange()
    {
        const string Program = """
            #nullable enable
            string?[] words = ["a", null, "b", "c"];
            List<int?> numbers = [1, null, 3];
            Console.WriteLine(words.Take(..^1).Last() ?? "null");
            Console.WriteLine(words.Take(^3..^2).First() ?? "null");
            Console.WriteLine(words.Take(1..3).Select(word => word?.Length).ToList().Count);
            Console.WriteLine(numbers.Take(^2..).FirstOrDefault()?.ToString() ?? "null");
            Console.WriteLine(numbers.Take(^2..).Contains(3));
            Console.WriteLine(words.Take(^2..).ToArray().GetType());
            """;

        Parity.Intercepted(Header + Program);
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void ARangeLeadsToTheWindowFromTheStartAndToAnOpaqueSequenceOverItFromTheEnd(RootKind root)
    {
        var start = UnitTable.Start(root);
        var select = start.Next(OperatorKind.Select)!;
        foreach (var source in new[] { start, select, start.Next(OperatorKind.Skip)!, select.Next(OperatorKind.Take)! })
        {
            var window = source.Next(OperatorKind.TakeRange)!;
            var opaque = source.Edge(new LinkStep(OperatorKind.TakeRange, true))!.Value.Next;
            var selected = opaque.Next(OperatorKind.Select)!;

            Assert.Same(source.Next(OperatorKind.Take)!.Next(OperatorKind.Skip), window);
            Assert.True(source.MayCollapse(OperatorKind.TakeRange));
            Assert.Equal((UnitKind.OpaqueSequence, window), (opaque.Kind, opaque.Source));
            Assert.Null(opaque.ReferenceClass);
            Assert.Equal((UnitKind.IEnumerableSelect, opaque), (selected.Kind, selected.Source));
            Assert.Equal("IEnumerableSelectIterator", selected.ReferenceClass);
            Assert.Same(selected, selected.Next(OperatorKind.Select));
            Assert.Equal(UnitKind.IEnumerableWhere, opaque.Next(OperatorKind.Where)!.Kind);
            Assert.All(
                Enum.GetValues<TerminalKind>(),
                kind => Assert.Equal(UnitTable.Start(root).Next(OperatorKind.WhereIndexed)!.Answer(kind),
                    opaque.Answer(kind)));
        }
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void ARangeFromTheEndOfASourceWithoutACountStandsOverTheSourceItself(RootKind root)
    {
        var ending = new LinkStep(OperatorKind.TakeRange, true);
        var where = UnitTable.Start(root).Next(OperatorKind.Where)!;
        var opaque = where.Edge(ending)!.Value.Next;
        var selected = opaque.Next(OperatorKind.Select)!;
        foreach (var source in new[] { where, where.Next(OperatorKind.Skip)!, opaque, selected })
        {
            var ended = source.Edge(ending)!.Value.Next;
            var skipped = ended.Edge(OperatorKind.Skip)!.Value;

            Assert.Equal((UnitKind.OpaqueSequence, source), (ended.Kind, ended.Source));
            Assert.Same(source.Next(OperatorKind.Take)!.Next(OperatorKind.Skip), source.Next(OperatorKind.TakeRange));
            Assert.Equal((UnitKind.IEnumerableSkipTake, ended), (skipped.Next.Kind, skipped.Next.Source));
            Assert.Equal((false, false, false), (skipped.MayCollapse, skipped.MayKeepSource, skipped.SplitsAnswers));
        }
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void ARangeAfterALinkThatTakesNoCountAndALinkThatOneOfItsFormsLacksAreRefusedWhereTheyStand(RootKind root)
    {
        const OperatorKind Ranged = OperatorKind.TakeRange;
        (OperatorKind[] Chain, int Link)[] refused =
        [
            ([OperatorKind.WhereIndexed, Ranged], 1),
            ([OperatorKind.SelectIndexed, Ranged], 1),
            ([OperatorKind.Append, Ranged], 1),
            ([Ranged, OperatorKind.Prepend], 1),
            ([Ranged, OperatorKind.SelectIndexed], 1),
            ([OperatorKind.Where, Ranged, OperatorKind.WhereIndexed], 2),
        ];

        foreach (var (chain, link) in refused)
        {
            var fold = UnitTable.Fold(root, chain, TerminalKind.Count);

            Assert.Equal((RefusalReason.LinkOutsideUnitTable, link), (fold.Refusal, fold.FailingLink));
        }
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void TheRangeThatTakesTheBodiesPastTheirBoundIsTheOneRefused(RootKind root)
    {
        OperatorKind[] held = [OperatorKind.Where, .. Enumerable.Repeat(OperatorKind.TakeRange, 4)];

        var past = UnitTable.Fold(root, [.. held, OperatorKind.TakeRange], TerminalKind.Sum);

        Assert.True(UnitTable.Fold(root, held, TerminalKind.Sum).Accepted);
        Assert.Equal((RefusalReason.CodeSize, held.Length), (past.Refusal, past.FailingLink));
    }

    [Fact]
    public void ARangeNeverRefusesAChainForItsCodeSizeThatWouldStandWithoutIt()
    {
        OperatorKind[] letters = [OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip, OperatorKind.Take];
        IEnumerable<OperatorKind[]> tails = [[]];
        for (var length = 0; length < 5; length++)
        {
            tails = [.. tails.SelectMany(tail => letters.Select<OperatorKind, OperatorKind[]>(op => [.. tail, op]))];
        }

        foreach (var root in Enum.GetValues<RootKind>())
        {
            foreach (var tail in tails)
            {
                var ranged = UnitTable.Fold(root, [OperatorKind.TakeRange, .. tail], TerminalKind.Last);
                var cut = UnitTable.Fold(
                    root, [OperatorKind.Take, OperatorKind.Skip, .. tail], TerminalKind.Last);

                Assert.True(ranged.Refusal != RefusalReason.CodeSize || cut.Refusal == RefusalReason.CodeSize);
            }
        }
    }

    [Theory]
    [InlineData("R")]
    [InlineData("WR")]
    [InlineData("KRT")]
    [InlineData("RWR")]
    public void AGenericCallSiteTakesARange(string chain)
    {
        var plan = EmitterPlans.Build(chain, TerminalKind.Count);
        var generic = plan with { ElementType = "T", TypeParameters = [new TypeParameter("T")] };

        Assert.True(Emitter.Check(plan).Accepted);
        Assert.True(Emitter.Check(generic).Accepted);
    }

    [Fact]
    public void AGenericSiteWithARangeGivesWhatSystemLinqGivesOverEachElementType()
    {
        const string Program = """
            var words = new[] { "a", "bb", "c", "dddd", "ee" };
            foreach (var range in new[] { 1..3, ^2.., 1..^1, ..^2, ^4..^1, 0..0, ^0.. })
            {
                T.Run("root " + range, () => G<string>.Root(words, range));
                T.Run("root of ints " + range, () => G<int>.Root(new[] { 3, 1, 4, 1, 5 }, range));
                T.Run("list " + range, () => G<string>.List(new List<string>(words), range, 1));
                T.Run("filtered " + range, () => G<string>.Filtered(words, x => x.Length < 3, range));
                T.Run("first " + range, () => G<string>.First(words, x => x.Length < 3, range));
                T.Run("twice " + range, () => G<string>.Twice(words, x => x != "c", range));
                T.Run("before " + range, () => G<string>.Mapped<int>(words, range, x => x.Length, 2));
                T.Run("behind " + range, () => G<string>.Behind<int>(words, x => x.Length, range));
                T.Run("filtered behind " + range,
                    () => G<string>.FilteredBehind<int>(words, x => x.Length, x => x > 1, range));
            }

            static class G<T>
            {
                public static string Root(T[] a, Range range) => string.Join(",", a.Take(range).ToArray());

                public static int List(List<T> a, Range range, int count) => a.Skip(count).Take(range).Count();

                public static string Filtered(T[] a, Func<T, bool> w, Range range) =>
                    string.Join(",", a.Where(w).Take(range).ToList());

                public static T First(T[] a, Func<T, bool> w, Range range) => a.Where(w).Take(range).FirstOrDefault();

                public static int Twice(T[] a, Func<T, bool> w, Range range) =>
                    a.Where(w).Take(range).Take(range).Count();

                public static string Mapped<TOut>(T[] a, Range range, Func<T, TOut> s, int count) =>
                    string.Join(",", a.Take(range).Select(s).Skip(count).ToList());

                public static string Behind<TOut>(T[] a, Func<T, TOut> s, Range range) =>
                    string.Join(",", a.Select(s).Take(range).ToArray());

                public static int FilteredBehind<TOut>(T[] a, Func<T, TOut> s, Func<TOut, bool> w, Range range) =>
                    a.Select(s).Where(w).Take(range).Count();
            }

            """;

        var result = Parity.Intercepted(Header + Program + Runtime);

        Assert.Equal(26, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AnAccumulatorOfTheCallersTypeBehindASelectAndARangeIsRefusedAtTheRange()
    {
        var plan = EmitterPlans.Generic("WS", TerminalKind.AggregateSeed);
        var range = new Stage(
            OperatorKind.TakeRange, ArgumentKind.Range, "global::System.Range", plan.Stages[^1].ResultElementType,
            EmitterPlans.At(7));
        var check = Emitter.Check(plan with { Stages = [.. plan.Stages, range] });

        Assert.Equal((RefusalReason.LinkOutsideUnitTable, 2), (check.Refusal, check.FailingLink));
    }

    [Fact]
    public void TheCountIsReadInsideTheAnswerAndABodyOfEachFormStandsBehindOneTest()
    {
        var text = Emitter.Emit(EmitterPlans.Build("SR", TerminalKind.ElementAt)).Render();

        var chosen = text.IndexOf("if (RangeBounds.EndsFromEnd(takeRange1))", StringComparison.Ordinal);
        var guarded = text.IndexOf("if (index >= 0)", chosen, StringComparison.Ordinal);
        var counted = text.IndexOf("RangeBounds.Resolve(takeRange1", StringComparison.Ordinal);

        Assert.True(chosen > 0 && guarded > chosen && counted > guarded, text);
        Assert.DoesNotContain("Enumerable.Take<int>(source, range).", text, StringComparison.Ordinal);
    }
}
