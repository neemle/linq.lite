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

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + (e as ArgumentException)?.ParamName); }
        }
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
