using Xunit;

namespace LinqLite.Integration.Tests;

// Count over arrays concatenated with an empty one reads the length of the array that is left (LINQ-363).
public sealed class EmptyConcatCountTests
{
    private const string Source = """
        using System;
        using System.Linq;

        var a = new[] { 1, 2, 3 };
        var none = new int[0];
        int[] absent = null!;
        object[] held = new string[] { "a", "b" };
        var nothing = new object[0];
        var words = new[] { "a" };
        var holes = new string?[] { "b", null };
        var maybe = new int?[] { 1, null };
        var unset = new int?[0];
        var pairs = new[] { (1, 2) };
        var unpaired = new (int, int)[0];
        var loose = new (int, int)?[] { null };
        var bound = new (int, int)?[0];
        var rows = new int[]?[] { null };
        var rowless = new int[]?[0];
        var named = new Name?[] { null };
        var unnamed = new Name?[0];
        var spans = new TimeSpan?[] { null };
        var spanless = new TimeSpan?[0];

        Row(() => none.Concat(a).Count());
        Row(() => a.Concat(none).Count());
        Row(() => none.Concat(none).Count());
        Row(() => a.Concat(a).Count());
        Row(() => none.Concat(a).Concat(none).Count());
        Row(() => none.Concat(none).Concat(a).Count());
        Row(() => nothing.Concat(held).Count());
        Row(() => held.Concat(nothing).Count());
        Row(() => absent.Concat(none).Count());
        Row(() => none.Concat(absent).Count());
        Row(() => words.Concat(holes).Count());
        Row(() => holes.Concat(words).Count());
        Row(() => unset.Concat(maybe).Count());
        Row(() => maybe.Concat(unset).Count());
        Row(() => unpaired.Concat(pairs).Count());
        Row(() => bound.Concat(loose).Count());
        Row(() => rowless.Concat(rows).Count());
        Row(() => unnamed.Concat(named).Count());
        Row(() => spanless.Concat(spans).Count());

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + (e as ArgumentException)?.ParamName); }
        }

        sealed class Name;
        """;

    [Fact]
    public void TheCountIsWhatSystemLinqGives() => Parity.Intercepted(Source);

    [Fact]
    public void TheCountIsWhatTheSizeOptimisedSystemLinqGives() => SizeOptHost.AssertSame(Source.Replace(
        "var a = new",
        "Console.WriteLine(AppContext.TryGetSwitch(\"System.Linq.Enumerable.IsSizeOptimized\", out var on) && on);\n"
        + "var a = new",
        StringComparison.Ordinal));
}
