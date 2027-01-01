using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// Which overload of Enumerable is which link, and the arguments its stage carries (LINQ-505, LINQ-516).
public sealed class LinqCallBindingTests
{
    private const string Parameters = """
        (int[] a, int[] b, string[] s, List<int> l, IEnumerable<int> e, IEqualityComparer<int> eq, IComparer<int> by) =>
        """;

    private static readonly string[] Bound =
    [
        "Chunk(int size) Chunk",
        "DefaultIfEmpty() DefaultIfEmpty",
        "DefaultIfEmpty(TSource defaultValue) DefaultIfEmptyValue",
        "Distinct() Distinct",
        "Distinct(IEqualityComparer<TSource> comparer) DistinctComparer",
        "DistinctBy(Func<TSource, TKey> keySelector) DistinctBy",
        "DistinctBy(Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer) DistinctBy",
        "Except(IEnumerable<TSource> second) Except",
        "Except(IEnumerable<TSource> second, IEqualityComparer<TSource> comparer) Except",
        "ExceptBy(IEnumerable<TKey> second, Func<TSource, TKey> keySelector) ExceptBy",
        "ExceptBy(IEnumerable<TKey> second, Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer) "
            + "ExceptBy",
        "GroupBy(Func<TSource, TKey> keySelector) GroupBy",
        "GroupBy(Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer) GroupBy",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector) GroupByElement",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, "
            + "IEqualityComparer<TKey> comparer) GroupByElement",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TKey, IEnumerable<TSource>, TResult> resultSelector) "
            + "GroupByResult",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TKey, IEnumerable<TSource>, TResult> resultSelector, "
            + "IEqualityComparer<TKey> comparer) GroupByResult",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, "
            + "Func<TKey, IEnumerable<TElement>, TResult> resultSelector) GroupByElementResult",
        "GroupBy(Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, "
            + "Func<TKey, IEnumerable<TElement>, TResult> resultSelector, IEqualityComparer<TKey> comparer) "
            + "GroupByElementResult",
        "GroupJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, IEnumerable<TInner>, TResult> resultSelector) GroupJoin",
        "GroupJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, IEnumerable<TInner>, TResult> resultSelector, "
            + "IEqualityComparer<TKey> comparer) GroupJoin",
        "Index() Index",
        "Intersect(IEnumerable<TSource> second) Intersect",
        "Intersect(IEnumerable<TSource> second, IEqualityComparer<TSource> comparer) Intersect",
        "IntersectBy(IEnumerable<TKey> second, Func<TSource, TKey> keySelector) IntersectBy",
        "IntersectBy(IEnumerable<TKey> second, Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer) "
            + "IntersectBy",
        "Join(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, "
            + "Func<TOuter, TInner, TResult> resultSelector) Join",
        "Join(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector, "
            + "Func<TOuter, TInner, TResult> resultSelector, IEqualityComparer<TKey> comparer) Join",
        "LeftJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, TInner, TResult> resultSelector) LeftJoin",
        "LeftJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, TInner, TResult> resultSelector, IEqualityComparer<TKey> comparer) "
            + "LeftJoin",
        "Order() Order",
        "Order(IComparer<T> comparer) Order",
        "OrderBy(Func<TSource, TKey> keySelector) OrderBy",
        "OrderBy(Func<TSource, TKey> keySelector, IComparer<TKey> comparer) OrderBy",
        "OrderByDescending(Func<TSource, TKey> keySelector) OrderByDescending",
        "OrderByDescending(Func<TSource, TKey> keySelector, IComparer<TKey> comparer) OrderByDescending",
        "OrderDescending() OrderDescending",
        "OrderDescending(IComparer<T> comparer) OrderDescending",
        "Reverse() Reverse",
        "Reverse() Reverse",
        "RightJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, TInner, TResult> resultSelector) RightJoin",
        "RightJoin(IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> "
            + "innerKeySelector, Func<TOuter, TInner, TResult> resultSelector, IEqualityComparer<TKey> comparer) "
            + "RightJoin",
        "SelectMany(Func<TSource, IEnumerable<TResult>> selector) SelectMany",
        "SelectMany(Func<TSource, int, IEnumerable<TResult>> selector) SelectManyIndexed",
        "SelectMany(Func<TSource, IEnumerable<TCollection>> collectionSelector, "
            + "Func<TSource, TCollection, TResult> resultSelector) SelectManyResult",
        "SelectMany(Func<TSource, int, IEnumerable<TCollection>> collectionSelector, "
            + "Func<TSource, TCollection, TResult> resultSelector) SelectManyResultIndexed",
        "SkipLast(int count) SkipLast",
        "SkipWhile(Func<TSource, bool> predicate) SkipWhile",
        "SkipWhile(Func<TSource, int, bool> predicate) SkipWhileIndexed",
        "TakeLast(int count) TakeLast",
        "TakeWhile(Func<TSource, bool> predicate) TakeWhile",
        "TakeWhile(Func<TSource, int, bool> predicate) TakeWhileIndexed",
        "ThenBy(Func<TSource, TKey> keySelector) ThenBy",
        "ThenBy(Func<TSource, TKey> keySelector, IComparer<TKey> comparer) ThenBy",
        "ThenByDescending(Func<TSource, TKey> keySelector) ThenByDescending",
        "ThenByDescending(Func<TSource, TKey> keySelector, IComparer<TKey> comparer) ThenByDescending",
        "Union(IEnumerable<TSource> second) Union",
        "Union(IEnumerable<TSource> second, IEqualityComparer<TSource> comparer) Union",
        "UnionBy(IEnumerable<TSource> second, Func<TSource, TKey> keySelector) UnionBy",
        "UnionBy(IEnumerable<TSource> second, Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer) "
            + "UnionBy",
        "Zip(IEnumerable<TSecond> second) Zip",
        "Zip(IEnumerable<TSecond> second, IEnumerable<TThird> third) Zip3",
        "Zip(IEnumerable<TSecond> second, Func<TFirst, TSecond, TResult> resultSelector) ZipSelector",
    ];

    // The chain of one link, and its stage: the kind, the argument kind, then each argument as it is held.
    public static TheoryData<string, string> Links => new()
    {
        { "a.Select(x => x.ToString()).Cast<object>()", "Cast: None" },
        { "s.Where(x => x.Length > 0).OfType<object>()", "OfType: None" },
        { "a.TakeWhile(x => x > 0)", "TakeWhile: Delegate predicate Func<int, bool>" },
        { "a.TakeWhile((x, i) => x > i)", "TakeWhileIndexed: Delegate predicate Func<int, int, bool>" },
        { "a.SkipWhile(x => x > 0)", "SkipWhile: Delegate predicate Func<int, bool>" },
        { "a.SkipWhile((x, i) => x > i)", "SkipWhileIndexed: Delegate predicate Func<int, int, bool>" },
        { "a.Index()", "Index: None" },
        { "a.Where(x => x > 0).DefaultIfEmpty()", "DefaultIfEmpty: None" },
        { "a.Where(x => x > 0).DefaultIfEmpty(7)", "DefaultIfEmptyValue: Fallback defaultValue int" },
        { "a.Reverse()", "Reverse: None" },
        { "l.AsEnumerable().Reverse()", "Reverse: None" },
        { "a.Distinct()", "Distinct: None" },
        { "a.Distinct(eq)", "DistinctComparer: Comparer comparer IEqualityComparer<int>" },
        { "a.DistinctBy(x => x % 3)", "DistinctBy: Delegate keySelector Func<int, int>" },
        {
            "a.DistinctBy(x => x % 3, eq)",
            "DistinctBy: Delegate keySelector Func<int, int>; Comparer comparer IEqualityComparer<int>"
        },
        { "a.Chunk(2)", "Chunk: Size size int" },
        { "a.Zip(b)", "Zip: Operand second IEnumerable<int>" },
        {
            "a.Zip(b, (x, y) => x + y)",
            "ZipSelector: Operand second IEnumerable<int>; Delegate resultSelector Func<int, int, int>"
        },
        { "a.Zip(b, s)", "Zip3: Operand second IEnumerable<int>; Operand third IEnumerable<string>" },
        { "a.SelectMany(x => b)", "SelectMany: Delegate selector Func<int, IEnumerable<int>>" },
        { "a.SelectMany((x, i) => b)", "SelectManyIndexed: Delegate selector Func<int, int, IEnumerable<int>>" },
        {
            "a.SelectMany(x => b, (x, y) => x + y)",
            "SelectManyResult: Delegate collectionSelector Func<int, IEnumerable<int>>; "
                + "Delegate resultSelector Func<int, int, int>"
        },
        {
            "a.SelectMany((x, i) => b, (x, y) => x + y)",
            "SelectManyResultIndexed: Delegate collectionSelector Func<int, int, IEnumerable<int>>; "
                + "Delegate resultSelector Func<int, int, int>"
        },
        { "a.Order()", "Order: None" },
        { "a.Order(by)", "Order: Comparer comparer IComparer<int>" },
        { "a.OrderDescending()", "OrderDescending: None" },
        { "a.OrderDescending(by)", "OrderDescending: Comparer comparer IComparer<int>" },
        { "a.OrderBy(x => -x)", "OrderBy: Delegate keySelector Func<int, int>" },
        {
            "a.OrderBy(x => -x, by)",
            "OrderBy: Delegate keySelector Func<int, int>; Comparer comparer IComparer<int>"
        },
        { "a.OrderByDescending(x => -x)", "OrderByDescending: Delegate keySelector Func<int, int>" },
        {
            "a.OrderByDescending(x => -x, by)",
            "OrderByDescending: Delegate keySelector Func<int, int>; Comparer comparer IComparer<int>"
        },
        { "a.Order().ThenBy(x => -x)", "ThenBy: Delegate keySelector Func<int, int>" },
        {
            "a.Order().ThenBy(x => -x, by)",
            "ThenBy: Delegate keySelector Func<int, int>; Comparer comparer IComparer<int>"
        },
        { "a.Order().ThenByDescending(x => -x)", "ThenByDescending: Delegate keySelector Func<int, int>" },
        {
            "a.Order().ThenByDescending(x => -x, by)",
            "ThenByDescending: Delegate keySelector Func<int, int>; Comparer comparer IComparer<int>"
        },
        { "a.Union(b)", "Union: Operand second IEnumerable<int>" },
        { "a.Union(b, eq)", "Union: Operand second IEnumerable<int>; Comparer comparer IEqualityComparer<int>" },
        { "a.Except(b)", "Except: Operand second IEnumerable<int>" },
        { "a.Except(b, eq)", "Except: Operand second IEnumerable<int>; Comparer comparer IEqualityComparer<int>" },
        { "a.Intersect(b)", "Intersect: Operand second IEnumerable<int>" },
        {
            "a.Intersect(b, eq)",
            "Intersect: Operand second IEnumerable<int>; Comparer comparer IEqualityComparer<int>"
        },
        {
            "a.UnionBy(b, x => x % 3)",
            "UnionBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>"
        },
        {
            "a.UnionBy(b, x => x % 3, eq)",
            "UnionBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>; "
                + "Comparer comparer IEqualityComparer<int>"
        },
        {
            "a.ExceptBy(b, x => x % 3)",
            "ExceptBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>"
        },
        {
            "a.ExceptBy(b, x => x % 3, eq)",
            "ExceptBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>; "
                + "Comparer comparer IEqualityComparer<int>"
        },
        {
            "a.IntersectBy(b, x => x % 3)",
            "IntersectBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>"
        },
        {
            "a.IntersectBy(b, x => x % 3, eq)",
            "IntersectBy: Operand second IEnumerable<int>; Delegate keySelector Func<int, int>; "
                + "Comparer comparer IEqualityComparer<int>"
        },
    };

    [Fact]
    public void TheOverloadsOfEnumerableThatBindToALaterLinkAreExactlyTheseOfTheirKinds()
    {
        var bound = Methods("System.Linq.Enumerable")
            .Select(method => (Method: method, Call: LinqCall.Bind(method)))
            .Where(one => one.Call?.Operator is { } op && OperatorTraits.Later(op))
            .Select(one => one.Method.Name + "(" + Listed(one.Method) + ") " + one.Call!.Operator)
            .ToList();

        Assert.Equal(Bound.Order(StringComparer.Ordinal), bound.Order(StringComparer.Ordinal));
    }

    // The same names over a query: the call is the provider's, never a link.
    [Fact]
    public void NoMethodOfQueryableBindsToALink()
    {
        var methods = Methods("System.Linq.Queryable").ToList();

        Assert.Contains(methods, method => method.Name == "Distinct");
        Assert.DoesNotContain(methods, method => LinqCall.Bind(method)?.Operator is not null);
    }

    [Theory]
    [InlineData("e.Distinct()")]
    [InlineData("e.TakeLast(1)")]
    [InlineData("e.Index()")]
    [InlineData("e.OrderBy(x => x)")]
    [InlineData("e.ExceptBy(b, x => x)")]
    public void AnExtensionOfTheCallerWithTheNameOfALinkDoesNotBind(string call)
    {
        const string Own = """
            using System;
            using System.Collections.Generic;

            static class Mine
            {
                public static IEnumerable<int> Distinct(this IEnumerable<int> source) => source;
                public static IEnumerable<int> TakeLast(this IEnumerable<int> source, int count) => source;
                public static IEnumerable<int> Index(this IEnumerable<int> source) => source;
                public static IEnumerable<int> OrderBy(this IEnumerable<int> source, Func<int, int> key) => source;
                public static IEnumerable<int> ExceptBy(
                    this IEnumerable<int> source, int[] second, Func<int, int> key) => source;
            }

            static class C
            {
                static object M(IEnumerable<int> e, int[] b) =>
            """;

        var method = Invoked(Own + call + ";\n}", "M");

        Assert.Equal("Mine", method.ContainingType.Name);
        Assert.Null(LinqCall.Bind(method));
    }

    [Theory]
    [InlineData("static void M(int[] a) => System.MemoryExtensions.Reverse(a.AsSpan());")]
    [InlineData("static void M(List<int> l) => l.Reverse();")]
    public void AReverseThatIsNotTheOneOfEnumerableDoesNotBind(string member)
    {
        var method = Invoked(
            "using System;\nusing System.Collections.Generic;\nstatic class C\n{\n    " + member + "\n}", "M");

        Assert.Equal("Reverse", method.Name);
        Assert.Null(LinqCall.Bind(method));
    }

    [Theory]
    [MemberData(nameof(Links))]
    public void ALinkBindsItsKindAndItsArgumentsInTheDeclaredOrder(string chain, string expected)
    {
        var stage = Planned(chain + ".ToArray()").Stages[^1];

        Assert.Equal(expected, Told(stage));
    }

    [Theory]
    [InlineData("a.SkipLast(1)", OperatorKind.SkipLast)]
    [InlineData("a.TakeLast(1)", OperatorKind.TakeLast)]
    public void ALinkFromTheEndBindsAsTheRangeThatRemembersIt(string chain, OperatorKind from)
    {
        var stage = Planned(chain + ".ToArray()").Stages[^1];

        Assert.Equal(OperatorKind.TakeRange, stage.Operator);
        Assert.Equal(from, stage.Origin);
    }

    // The proven range code is the code that runs: behind any link the plan is that of the Take of the range.
    [Theory]
    [InlineData("SkipLast(2)", "Take(..^2)")]
    [InlineData("TakeLast(2)", "Take(^2..)")]
    public void ALinkFromTheEndPlansAsTheTakeOfItsRange(string counted, string ranged)
    {
        foreach (var chain in new[] { "a", "l", "l.Where(x => x > 0)", "a.Select(x => x)", "a.Skip(1).Take(3)" })
        {
            var (first, second) = Pair(chain + "." + counted + ".ToArray()", chain + "." + ranged + ".ToArray()");
            var written = second.Stages[^1];

            // What differs is what the stand-down needs to call System.Linq's own method: its name and element.
            var made = first.Stages[^1] with
            {
                Origin = null,
                Location = written.Location,
                TypeArguments = written.TypeArguments,
            };
            Assert.Equal(written, made);
        }
    }

    // A non-empty array passes through: past the length test the chain is the array root's, without the link.
    [Theory]
    [InlineData("a.DefaultIfEmpty().Where(x => x > 0).ToArray()", "a.Where(x => x > 0).ToArray()")]
    [InlineData("a.DefaultIfEmpty(7).Select(x => x).Count()", "a.Select(x => x).Count()")]
    public void BehindDefaultIfEmptyANonEmptyArrayHasTheArrayRootsPlan(string linked, string bare)
    {
        var (first, second) = Pair(linked, bare);

        var chosen = Assert.Single(DefaultedChoice.Without(new ChainShape(first, new PlanFold(first))));
        var root = new ChainShape(second, new PlanFold(second));

        Assert.Equal(root.Plan.Root, chosen.Plan.Root);
        Assert.Equal(root.State, chosen.State);
        Assert.Equal(root.Plan.Stages, chosen.Plan.Stages.Select(
            (stage, at) => stage with { Location = root.Plan.Stages[at].Location }));
    }

    [Theory]
    [InlineData("a.Distinct()")]
    [InlineData("a.Index()")]
    [InlineData("a.Reverse()")]
    [InlineData("a.Where(x => x > 0).DefaultIfEmpty()")]
    [InlineData("a.Order()")]
    [InlineData("a.OrderDescending()")]
    public void TwoLinksWithoutAnArgumentOfOneKindMakeOneShape(string chain)
    {
        var (first, second) = Pair(chain + ".ToArray()", chain + ".ToArray()");

        var stage = first.Stages[^1];
        Assert.Equal(ArgumentKind.None, stage.ArgumentKind);
        Assert.Null(stage.ParamName);
        Assert.Empty(stage.Rest);
        Assert.NotEqual(first, second);
        Assert.Equal(stage, second.Stages[^1] with { Location = stage.Location });
        Assert.NotNull(Emitter.ShareKey(first));
        Assert.Equal(Emitter.ShareKey(first), Emitter.ShareKey(second));
    }

    [Theory]
    [InlineData("a.ExceptBy(l, x => x, eq)", "a.ExceptBy(comparer: eq, keySelector: x => x, second: l)")]
    [InlineData("a.IntersectBy(l, x => x)", "a.IntersectBy(keySelector: x => x, second: l)")]
    [InlineData("a.UnionBy(l, x => x)", "a.UnionBy(keySelector: x => x, second: l)")]
    [InlineData("a.Union(l, eq)", "a.Union(comparer: eq, second: l)")]
    [InlineData("a.Except(l, eq)", "a.Except(comparer: eq, second: l)")]
    [InlineData("a.Intersect(l, eq)", "a.Intersect(comparer: eq, second: l)")]
    [InlineData("a.Zip(l, (x, y) => x)", "a.Zip(resultSelector: (int x, int y) => x, second: l)")]
    [InlineData("a.Zip(l, s)", "a.Zip(third: s, second: l)")]
    [InlineData("a.Zip(l, s)", "Enumerable.Zip(third: s, second: l, first: a)")]
    [InlineData("a.Concat(l)", "Enumerable.Concat(second: l, first: a)")]
    [InlineData("a.Union(l)", "Enumerable.Union(second: l, first: a)")]
    [InlineData(
        "a.Join(l, x => x, y => y, (x, y) => x)",
        "a.Join(resultSelector: (int x, int y) => x, innerKeySelector: y => y, outerKeySelector: x => x, inner: l)")]
    [InlineData(
        "a.GroupJoin(l, x => x, y => y, (x, ys) => x)",
        "a.GroupJoin(resultSelector: (int x, IEnumerable<int> ys) => x, innerKeySelector: y => y, "
            + "outerKeySelector: x => x, inner: l)")]
    [InlineData(
        "a.LeftJoin(l, x => x, y => y, (x, y) => x)",
        "a.LeftJoin(resultSelector: (int x, int y) => x, innerKeySelector: y => y, outerKeySelector: x => x, "
            + "inner: l)")]
    [InlineData(
        "a.RightJoin(l, x => x, y => y, (x, y) => y)",
        "a.RightJoin(resultSelector: (int x, int y) => y, innerKeySelector: y => y, outerKeySelector: x => x, "
            + "inner: l)")]
    [InlineData("a.OrderBy(x => x, by)", "a.OrderBy(comparer: by, keySelector: x => x)")]
    public void NamedAndReorderedArgumentsMakeTheStageOfTheDeclaredOrder(string written, string reordered)
    {
        var (first, second) = Pair(written + ".ToArray()", reordered + ".ToArray()");

        var stage = first.Stages[0];
        Assert.Equal(Told(stage), Told(second.Stages[0]));
        Assert.Equal(stage.OperandRoot, second.Stages[0].OperandRoot);
        Assert.Equal(stage, second.Stages[0] with { Location = stage.Location });
        Assert.Equal(Emitter.ShareKey(first), Emitter.ShareKey(second));
    }

    // The arguments print as they are evaluated, in the order written; the chain then answers from the declared one.
    [Theory]
    [InlineData("a.ExceptBy(comparer: C(), keySelector: K(), second: B()).ToArray()", "ExceptBy")]
    [InlineData("a.UnionBy(keySelector: K(), second: B()).ToArray()", "UnionBy")]
    [InlineData("a.Zip(resultSelector: (int x, int y) => x * 10 + y, second: B()).ToArray()", "Zip")]
    [InlineData("a.Zip(third: B(), second: l.Where(p)).ToArray()", "Zip")]
    [InlineData("a.Zip(third: Enumerable.Repeat(8, 4), second: new Queue<int>(a)).ToList()", "Zip")]
    [InlineData("a.OrderBy(comparer: null, keySelector: K()).ToArray()", "OrderBy")]
    public void NamedAndReorderedArgumentsAnswerAsSystemLinq(string chain, string operatorName)
    {
        const string Locals = """
            Func<int[]> B = () => { Console.Write("second "); return new[] { 2, 4, 9 }; };
            Func<Func<int, int>> K = () => { Console.Write("key "); return x => x % 3; };
            Func<IEqualityComparer<int>?> C = () => { Console.Write("comparer "); return null; };

            """;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([chain], Locals), operatorName + ".To");
    }

    [Theory]
    [InlineData("a.Distinct()", "a.Distinct(eq)")]
    [InlineData("a.DistinctBy(x => x)", "a.DistinctBy(x => x, eq)")]
    [InlineData("a.Union(b)", "a.Union(b, eq)")]
    [InlineData("a.ExceptBy(b, x => x)", "a.ExceptBy(b, x => x, eq)")]
    [InlineData("a.OrderBy(x => x)", "a.OrderBy(x => x, by)")]
    [InlineData("a.Order()", "a.Order(by)")]
    public void TwoLinksThatDifferOnlyInAComparerShareNoDocument(string without, string with)
    {
        var (first, second) = Pair(without + ".ToArray()", with + ".ToArray()");

        Assert.NotEqual(Emitter.ShareKey(first), Emitter.ShareKey(second));
        Assert.Equal(2, PlanSources.Group(EquatableArray.From(new[] { first, second }))
            .Select(document => document.Hint).Distinct().Count());
    }

    [Fact]
    public void ALinkWithoutAnArgumentHasNoCarrierFieldAndTakesTheSourceAlone()
    {
        const string Twice = """
            using System.Linq;

            class Program
            {
                static void Main() { }
                static object M0(int[] a) => a.Distinct().ToArray();
                static object M1(int[] a) => a.Distinct().ToArray();
            }
            """;

        var document = Assert.Single(Documents(Harness.Generate([Twice]), "Distinct0_1"));

        Assert.Equal(["_source"], Fields(document));
        Assert.Equal(["source"], ParameterNames(Method(document, "Distinct0_0")));
    }

    // ExceptBy with a comparer is the link of a sequence, a delegate and a comparer.
    [Fact]
    public void ALinkOfThreeArgumentsHoldsEachChecksAllButTheComparerAndReleasesEach()
    {
        const string Chain = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            class Program
            {
                static void Main() { }
                static object M(int[] a, int[] b, Func<int, int> f, IEqualityComparer<int> c) =>
                    a.ExceptBy(b, f, c).ToArray();
            }
            """;

        var document = Assert.Single(Documents(Harness.Generate([Chain]), "ExceptBy0_0"));
        var link = Method(document, "ExceptBy0");

        Assert.Equal(["first", "second", "keySelector", "comparer", "slot"], ParameterNames(link));
        Assert.Equal(["first", "second", "keySelector"], Checked(link));
        var held = Fields(document).Where(field => field != "_source").ToList();
        Assert.Equal(3, held.Count);
        var terminal = Method(document, "ToArray1").Body!.ToString();
        Assert.All(held, field => Assert.Contains("chain." + field + " = null;", terminal, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("first", "gone.ExceptBy(a, f, c)")]
    [InlineData("second", "a.ExceptBy(gone, f, c)")]
    [InlineData("keySelector", "a.ExceptBy(a, nil, c)")]
    [InlineData("second", "a.ExceptBy(gone, nil, c)")]
    [InlineData("", "a.ExceptBy(a, f, (IEqualityComparer<int>?)null)")]
    public void ANullArgumentOfAThreeArgumentLinkRaisesAsSystemLinqAndANullComparerDoesNot(
        string raised, string link)
    {
        const string Locals = """
            int[] gone = null!;
            Func<int, int> nil = null!;
            IEqualityComparer<int> c = EqualityComparer<int>.Default;
            Console.Write(new object[] { gone, nil, c }.Length == 3 ? "" : "?");

            """;
        var program = LaterOperatorPrograms.Wrap([link + ".ToArray()"], Locals);

        var run = Harness.Report(program);

        Assert.Contains(ReportReader.Chains(run.Report),
            chain => chain.Chain == "ExceptBy.ToArray" && chain.Outcome == "Intercepted");
        var classic = Harness.Classic(program);
        Assert.Contains(raised.Length == 0 ? "0:" : "0!ArgumentNullException" + raised, classic.Output,
            StringComparison.Ordinal);
        Parity.AssertIntercepted(classic, run.Result);
    }

    private static IEnumerable<CompilationUnitSyntax> Documents(GeneratedRun run, string method) =>
        run.Sources.Select(source => CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot())
            .Where(root => root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Any(declared => declared.Identifier.Text == method));

    private static MethodDeclarationSyntax Method(CompilationUnitSyntax document, string name) =>
        document.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Single(method => method.Identifier.Text == name);

    private static List<string> Fields(CompilationUnitSyntax document) =>
    [
        .. document.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(type => type.Identifier.Text == "Carrier")
            .Members.OfType<FieldDeclarationSyntax>()
            .SelectMany(field => field.Declaration.Variables).Select(variable => variable.Identifier.Text),
    ];

    private static List<string> ParameterNames(MethodDeclarationSyntax method) =>
        [.. method.ParameterList.Parameters.Select(parameter => parameter.Identifier.Text)];

    // The names the method raises ArgumentNullException with, in the order it checks them.
    private static List<string> Checked(MethodDeclarationSyntax method) =>
    [
        .. method.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
            .Where(made => made.Type.ToString() == "ArgumentNullException")
            .Select(made => ((LiteralExpressionSyntax)made.ArgumentList!.Arguments[0].Expression).Token.ValueText),
    ];

    private static string Told(Stage stage)
    {
        var arguments = stage.ArgumentKind == ArgumentKind.None ? "None"
            : stage.ArgumentKind + " " + stage.ParamName + " " + Short(stage.ArgumentType);
        var rest = string.Concat(stage.Rest.Select(
            argument => "; " + argument.Kind + " " + argument.ParamName + " " + Short(argument.Type)));
        return stage.Operator + ": " + arguments + rest;
    }

    // The type as the plan spells it, without the namespaces and the nullable mark.
    private static string Short(string type) => type.Replace("global::", string.Empty, StringComparison.Ordinal)
        .Replace("System.Collections.Generic.", string.Empty, StringComparison.Ordinal)
        .Replace("System.", string.Empty, StringComparison.Ordinal)
        .Replace("?", string.Empty, StringComparison.Ordinal);

    // The parameters behind the source, without the nullable marks.
    private static string Listed(IMethodSymbol method) => string.Join(", ", method.Parameters.Skip(1).Select(
        parameter => parameter.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            .Replace("?", string.Empty, StringComparison.Ordinal) + " " + parameter.Name));

    private static IEnumerable<IMethodSymbol> Methods(string type) =>
        Harness.Compiled([string.Empty]).Output.GetTypeByMetadataName(type)!.GetMembers().OfType<IMethodSymbol>()
            .Where(method => method.MethodKind == MethodKind.Ordinary && method.IsExtensionMethod);

    // The method the body of the named member calls.
    private static IMethodSymbol Invoked(string source, string member)
    {
        var (model, invocation) = Body(source, member);
        return Assert.IsAssignableFrom<IMethodSymbol>(model.GetSymbolInfo(invocation).Symbol);
    }

    private static (SemanticModel Model, InvocationExpressionSyntax End) Body(string source, string member)
    {
        var compilation = (CSharpCompilation)Harness.Compiled([source]).Output;
        var tree = compilation.SyntaxTrees.Single();
        var declared = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Single(method => method.Identifier.Text == member);
        return (compilation.GetSemanticModel(tree),
            Assert.IsType<InvocationExpressionSyntax>(declared.ExpressionBody!.Expression));
    }

    private static ChainPlan Planned(string chain) => Pair(chain, chain).First;

    private static (ChainPlan First, ChainPlan Second) Pair(string first, string second)
    {
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nclass Program\n{\n"
            + "    static void Main() { }\n    static object C0" + Parameters + " " + first + ";\n    "
            + "static object C1" + Parameters + " " + second + ";\n}";
        return (Plan(source, "C0"), Plan(source, "C1"));
    }

    private static ChainPlan Plan(string source, string member)
    {
        var (model, end) = Body(source, member);
        Assert.DoesNotContain(model.GetDiagnostics(), one => one.Severity == DiagnosticSeverity.Error);
        return Assert.IsType<ChainPlan>(ChainFinder.Find(model, end, TestContext.Current.CancellationToken));
    }
}
