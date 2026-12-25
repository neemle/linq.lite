using Xunit;

namespace LinqLite.Integration.Tests;

// The size of a root is a number also where its walk asks IsEmpty: every chain over every root compiles and answers.
public sealed class RootDefaultIfEmptyTests
{
    private const string Roots = """
        var hashed = System.Collections.Immutable.ImmutableHashSet.Create(1, 2, 3);
        var unhashed = System.Collections.Immutable.ImmutableHashSet<int>.Empty;
        IEnumerable<int> hidden = new int[0];
        HashSet<int>[] sets = { new(), new() { 1, 2, 3 } };
        Queue<int>[] queues = { new(), new(new[] { 1, 2, 3 }) };
        Stack<int>[] stacks = { new(), new(new[] { 1, 2, 3 }) };
        SortedSet<int>[] sorted = { new(), new() { 1, 2, 3 } };
        LinkedList<int>[] linked = { new(), new(new[] { 1, 2, 3 }) };
        Dictionary<int, int>[] maps = { new(), new() { [1] = 1, [2] = 2 } };
        System.Collections.Immutable.ImmutableList<int>[] frozen =
            { System.Collections.Immutable.ImmutableList<int>.Empty,
                System.Collections.Immutable.ImmutableList.Create(1, 2, 3) };
        System.Collections.Immutable.ImmutableArray<int>[] views =
            { System.Collections.Immutable.ImmutableArray<int>.Empty,
                System.Collections.Immutable.ImmutableArray.Create(1, 2, 3) };
        ArraySegment<int>[] segments = { new(new int[0]), new(new[] { 1, 2, 3 }) };
        System.Collections.ObjectModel.Collection<int>[] boxed = { new(), new(new List<int> { 1, 2, 3 }) };
        string[] texts = { "", "abc" };
        int[][,] grids = { new int[0, 0], new[,] { { 1, 2 }, { 3, 4 } } };

        """;

    private static readonly string[] Disposed =
    [
        "unhashed.Where(p).DefaultIfEmpty().ToArray()", "hashed.Where(p).DefaultIfEmpty().ToArray()",
        "unhashed.Where(p).DefaultIfEmpty(7).ToArray()", "hashed.Where(p).DefaultIfEmpty(7).ToArray()",
    ];

    private static readonly string[] Sources =
    [
        "unhashed", "hashed", "sets[0]", "sets[1]", "queues[0]", "queues[1]", "stacks[0]", "stacks[1]",
        "sorted[0]", "sorted[1]", "linked[0]", "linked[1]", "maps[0].Keys", "maps[1].Keys", "maps[0].Values",
        "maps[1].Values", "frozen[0]", "frozen[1]", "views[0]", "views[1]", "segments[0]", "segments[1]",
        "boxed[0]", "boxed[1]", "texts[0].Select(c => (int)c)", "texts[1].Select(c => (int)c)", "hidden", "none",
        "a", "l", "grids[0].Cast<int>()", "grids[1].Cast<int>()",
    ];

    private static readonly string[] Links =
    [
        ".Where(p).DefaultIfEmpty().ToArray()", ".Select(f).DefaultIfEmpty(7).ToArray()",
        ".Where(p).DefaultIfEmpty().ToList()", ".Where(p).Reverse().ToArray()", ".Distinct().ToArray()",
        ".Where(p).Union(a).ToArray()", ".Select(f).Except(a).ToList()",
    ];

    private static readonly string[] Others =
    [
        ".Where(p).DefaultIfEmpty().Count()", ".Where(p).DefaultIfEmpty().Last()", ".Distinct().Count()",
        ".Distinct().ToList()", ".Concat(hidden).Count()", ".Concat(hidden).ToList()", ".Concat(a).Sum()",
        ".Append(7).ToArray()", ".Append(7).Count()", ".Where(p).Any()", ".Any()", ".ToArray()",
    ];

    [Fact]
    public void DefaultIfEmptyToArrayOverAnImmutableHashSetIsInterceptedAndAnswersAsSystemLinqDoes() =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(Disposed, Roots), "DefaultIfEmpty");

    [Fact]
    public void DefaultIfEmptyOverEveryRootAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(LaterOperatorPrograms.Wrap(Chains(Sources, Links), Roots));

    [Fact]
    public void TheOtherUsesOfTheSizeOfAnImmutableHashSetAnswerAsSystemLinqDoes() =>
        Parity.Intercepted(LaterOperatorPrograms.Wrap(Chains(["unhashed", "hashed"], Others), Roots));

    private static IEnumerable<string> Chains(IReadOnlyList<string> sources, IReadOnlyList<string> links) =>
        sources.SelectMany(source => links.Select(link => source + link));
}
