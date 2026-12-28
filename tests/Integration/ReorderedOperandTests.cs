using Xunit;

namespace LinqLite.Integration.Tests;

// Named arguments written in another order than declared, for every link with a second sequence (LINQ-516). Each
// argument prints as it is made and each sequence as it is read, so the program shows both orders.
public sealed class ReorderedOperandTests
{
    private const string Locals = """
        IEnumerable<int> Read(string name)
        {
            Console.Write("open-" + name + " ");
            try
            {
                for (var i = 2; i < 6; i++)
                {
                    Console.Write(name + i + " ");
                    yield return i;
                }
            }
            finally
            {
                Console.Write("close-" + name + " ");
            }
        }

        T Made<T>(string name, T value)
        {
            Console.Write("made-" + name + " ");
            return value;
        }

        int[] Fail() => Made<int[]>("fail", null!) ?? throw new InvalidOperationException("argument");

        Func<int, int> nil = null!;
        int[] gone = null!;
        Console.Write(new object[] { nil, gone }.Length == 2 ? "" : "?");
        var A = () => Made("source", new[] { 1, 2, 3, 4, 5 });
        var B = () => Made("second", new[] { 2, 4, 9 });
        var L = () => Made("list", new List<int> { 3, 5, 7 });
        var H = () => Made("set", new HashSet<int> { 4, 5 });
        var E = () => Made("read", Read("e"));
        var K = () => Made<Func<int, int>>("key", x => x % 3);
        var O = () => Made<Func<int, int>>("outer", x => x % 3);
        var I = () => Made<Func<int, int>>("inner", x => x % 3);
        var R = () => Made<Func<int, int, int>>("result", (x, y) => x * 10 + y);
        var G = () => Made<Func<int, IEnumerable<int>, int>>("group", (x, ys) => ys.Aggregate(x, (t, y) => t * 10 + y));
        var C = () => Made<IEqualityComparer<int>>("comparer", EqualityComparer<int>.Default);
        _ = new object[] { (Func<int[]>)Fail, A, B, L, H, E, K, O, I, R, G, C };

        """;

    [Theory]
    [InlineData("Zip", "a.Zip(third: L(), second: B()).ToArray()")]
    [InlineData("Zip", "a.Zip(third: B(), second: E()).ToList()")]
    [InlineData("Zip", "a.Zip(third: H(), second: L()).Count()")]
    [InlineData("Zip", "l.Zip(third: E(), second: H()).ToArray()")]
    [InlineData("Zip", "a.Zip(third: Enumerable.Range(10, 3), second: L()).ToArray()")]
    [InlineData("Zip", "a.Zip(third: L(), second: Enumerable.Repeat(8, 3)).ToArray()")]
    [InlineData("Zip", "a.Zip(resultSelector: R(), second: L()).ToArray()")]
    [InlineData("Union", "a.Union(comparer: C(), second: L()).ToArray()")]
    [InlineData("Except", "l.Except(comparer: C(), second: B()).ToList()")]
    [InlineData("Intersect", "a.Intersect(comparer: C(), second: E()).ToArray()")]
    [InlineData("UnionBy", "a.UnionBy(keySelector: K(), second: B()).ToArray()")]
    [InlineData("UnionBy", "a.UnionBy(comparer: C(), keySelector: K(), second: L()).ToList()")]
    [InlineData("ExceptBy", "a.ExceptBy(keySelector: K(), second: B()).ToArray()")]
    [InlineData("ExceptBy", "l.ExceptBy(comparer: C(), keySelector: K(), second: E()).ToList()")]
    [InlineData("IntersectBy", "a.IntersectBy(keySelector: K(), second: L()).ToArray()")]
    [InlineData("IntersectBy", "a.IntersectBy(comparer: C(), keySelector: K(), second: B()).Count()")]
    [InlineData("Join",
        "a.Join(resultSelector: R(), innerKeySelector: I(), outerKeySelector: O(), inner: B()).ToArray()")]
    [InlineData("Join",
        "l.Join(comparer: C(), resultSelector: R(), innerKeySelector: I(), outerKeySelector: O(), inner: E())"
            + ".ToList()")]
    [InlineData("GroupJoin",
        "a.GroupJoin(resultSelector: G(), innerKeySelector: I(), outerKeySelector: O(), inner: L()).ToArray()")]
    [InlineData("LeftJoin",
        "a.LeftJoin(resultSelector: R(), innerKeySelector: I(), outerKeySelector: O(), inner: B()).ToArray()")]
    [InlineData("RightJoin",
        "l.RightJoin(resultSelector: R(), innerKeySelector: I(), outerKeySelector: O(), inner: H()).ToList()")]
    [InlineData("Concat", "Enumerable.Concat(second: B(), first: A()).ToArray()")]
    [InlineData("Union", "Enumerable.Union(second: L(), first: A()).ToArray()")]
    [InlineData("Except", "Enumerable.Except(second: E(), first: A()).ToList()")]
    [InlineData("Intersect", "Enumerable.Intersect(second: B(), first: A()).ToArray()")]
    [InlineData("Zip", "Enumerable.Zip(second: L(), first: A()).ToArray()")]
    [InlineData("Zip", "Enumerable.Zip(third: B(), second: L(), first: A()).ToArray()")]
    [InlineData("UnionBy", "Enumerable.UnionBy(keySelector: K(), second: B(), first: A()).ToArray()")]
    [InlineData("Join",
        "Enumerable.Join(a, resultSelector: R(), innerKeySelector: I(), outerKeySelector: O(), inner: L()).ToArray()")]
    [InlineData("Join",
        "Enumerable.Join(outer: a, inner: L(), outerKeySelector: O(), innerKeySelector: I(), resultSelector: R())"
            + ".ToArray()")]
    [InlineData("Join",
        "Enumerable.Join(inner: B(), outer: A().Where(x => x > 1), resultSelector: R(), innerKeySelector: I(),"
            + " outerKeySelector: O()).ToList()")]
    [InlineData("GroupJoin",
        "Enumerable.GroupJoin(resultSelector: G(), inner: B(), outer: A(), innerKeySelector: I(),"
            + " outerKeySelector: O()).ToArray()")]
    [InlineData("LeftJoin",
        "Enumerable.LeftJoin(outer: l, inner: H(), outerKeySelector: O(), innerKeySelector: I(), resultSelector: R())"
            + ".ToArray()")]
    [InlineData("RightJoin",
        "Enumerable.RightJoin(inner: E(), resultSelector: R(), outer: A(), innerKeySelector: I(),"
            + " outerKeySelector: O()).Count()")]
    public void AnswersAndOrdersAreSystemLinqs(string operatorName, string chain)
    {
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([chain], Locals), operatorName + ".");
    }

    // Each static join with outer: named, in the declared order and in another, over an array and behind a link.
    [Theory]
    [InlineData("Join", "R()")]
    [InlineData("GroupJoin", "G()")]
    [InlineData("LeftJoin", "R()")]
    [InlineData("RightJoin", "R()")]
    public void AStaticJoinWithOuterNamedIsTakenInBothOrdersAndBehindALink(string join, string result)
    {
        string[] outers = ["A()", "A().Where(x => x > 1)"];
        var chains = outers.SelectMany(outer => new[]
        {
            "Enumerable." + join + "(outer: " + outer + ", inner: B(), outerKeySelector: O(), "
                + "innerKeySelector: I(), resultSelector: " + result + ").ToArray()",
            "Enumerable." + join + "(inner: B(), resultSelector: " + result + ", outer: " + outer + ", "
                + "innerKeySelector: I(), outerKeySelector: O()).ToArray()",
        });

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), join + ".");
    }

    // A null argument, an argument that raises and a sequence that raises when it is read.
    [Theory]
    [InlineData("Zip", "a.Zip(third: gone, second: B()).Count()", "0!ArgumentNullExceptionthird")]
    [InlineData("Zip", "a.Zip(third: L(), second: gone).Count()", "0!ArgumentNullExceptionsecond")]
    [InlineData("Zip", "a.Zip(third: gone, second: gone).Count()", "0!ArgumentNullExceptionsecond")]
    [InlineData("Zip", "a.Zip(third: B(), second: Fail()).Count()", "made-fail 0!InvalidOperationException")]
    [InlineData("Zip", "Enumerable.Zip(third: B(), second: L(), first: gone).Count()", "0!ArgumentNullExceptionfirst")]
    [InlineData("UnionBy", "a.UnionBy(keySelector: K(), second: gone).Count()", "0!ArgumentNullExceptionsecond")]
    [InlineData("UnionBy", "a.UnionBy(keySelector: nil, second: B()).Count()", "0!ArgumentNullExceptionkeySelector")]
    [InlineData("ExceptBy", "a.ExceptBy(keySelector: nil, second: gone).Count()", "0!ArgumentNullExceptionsecond")]
    [InlineData("IntersectBy", "a.IntersectBy(keySelector: K(), second: Fail()).Count()",
        "0!InvalidOperationException")]
    [InlineData("Join",
        "a.Join(resultSelector: R(), innerKeySelector: nil, outerKeySelector: O(), inner: gone).Count()",
        "0!ArgumentNullExceptioninner")]
    [InlineData("Except", "Enumerable.Except(second: gone, first: A()).Count()", "0!ArgumentNullExceptionsecond")]
    [InlineData("Join",
        "Enumerable.Join(inner: B(), outer: gone, outerKeySelector: O(), innerKeySelector: I(), resultSelector: R())"
            + ".Count()",
        "0!ArgumentNullExceptionouter")]
    public void FailuresAreSystemLinqsWithTheParameterAndTheMoment(string operatorName, string chain, string raised)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Locals);

        Assert.Contains(raised, Harness.Classic(source).Output, StringComparison.Ordinal);
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(source, operatorName + ".");
    }
}
