using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

internal static class ConcatLazyTests
{
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public sealed class Loud { public static implicit operator int(Loud value) => 0; }
        public sealed class Key { public override int GetHashCode() => throw new NotImplementedException(); }
        public static class Adders { public static void Add(this List<int> list, string text) { } }
        namespace Other
        {
            public static class Enumerable
            {
                public static IEnumerable<int> Where(this IEnumerable<int> source, Func<int, bool> predicate) => source;
            }
        }
        public static class C
        {
            private sealed class Hidden : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => throw new NotImplementedException();
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
        """;

    private const string Parameters = "int[] a, int[] b, int[] c, int n, object o, "
        + "Func<int, bool> p, Func<int, bool> q, Func<int, int> s, Loud e, Key k, dynamic d";

    private static readonly string[] Admitted =
    [
        "a.Where(x => x > 1).Concat(b.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Select(y => y + 1).Skip(1)).ToArray()",
        "a.Select(x => x + 1).Concat(b.Where(y => y > 1).Append(1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Take(n)).ToArray()",
        "Enumerable.Concat(Enumerable.Where(a, x => x > 1), Enumerable.Where(b, y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat((b.Where(y => y > 1))).ToArray()",
        "a.Where(x => x > 1).Concat((b).Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Where(predicate: y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { n }.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { 'c' }.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new HashSet<int>().Where(y => y > 1)).ToArray()",
    ];

    private static readonly string[] Refused =
    [
        "a.Where(x => x > 1).Concat(b.Where(q)).ToArray()",
        "a.Where(p).Concat(b.Where(y => y > 1)).ToArray()",
        "a.Select(s).Concat(b.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Select(s).Concat(b.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Concat(c)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Where(y => y > 1).Concat(c)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Distinct()).ToArray()",
        "a.Where(x => x > 1).Concat(b.Where((Func<int, bool>)null!)).ToArray()",
        "Enumerable.Concat(Enumerable.Where(a, x => x > 1), Enumerable.Where(b, q)).ToArray()",
        "Enumerable.Concat(Enumerable.Where(a, p), Enumerable.Where(b, y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new HashSet<Key> { k }.Select(y => 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new SortedSet<Key> { k }.Select(y => 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new HashSet<int> { n }.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new HashSet<int> { n }).ToArray()",
        "a.Where(x => x > 1).Concat(new SortedSet<int> { 1 }).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { d }.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { \"abc\" }).ToArray()",
        "a.Where(x => x > 1).Concat((IEnumerable<int>)new List<int> { \"abc\" }).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { \"abc\" }.Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { 1, \"abc\" }).ToArray()",
        "a.Where(x => x > 1).Concat(b.Reverse()).ToArray()",
        "a.Where(x => x > 1).Concat(b.Zip(c, (y, z) => y + z)).ToArray()",
        "a.Where(x => x > 1).Concat(new int[] { d }).ToArray()",
        "a.Where(x => x > 1).Concat(new List<int> { (int)(object)d }.Where(y => y > 1)).ToArray()",
    ];

    private static readonly string[] Characterized =
    [
        "a.Where(x => x > 1).Concat(b.Where(y => y > 1).Skip((int)o)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Where(y => y > 1).Skip(e)).ToArray()",
        "a.Where(x => x > 1).Concat(((int[])o).Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.ToArray().Where(y => y > 1)).ToArray()",
        "a.Where(x => x > 1).Concat(b.OrderBy(y => y)).ToArray()",
        "a.Where(x => x > 1).Concat(b.Where(predicate: q)).ToArray()",
        "a.Where(x => x > 1).Concat(Other.Enumerable.Where(b, y => y > 1)).ToArray()",
    ];

    private static readonly string[] SetOperands =
    [
        "a.Concat(b).Concat(new HashSet<int> { n }).Count()", "a.Concat(b).Concat(new int[] { d }).Count()",
        "a.Concat(b).Concat(new List<int> { d }).Count()", "a.Concat(b).Concat(new List<int> { \"abc\" }).Count()",
    ];

    internal static readonly (string Name, Action Check)[] All =
    [
        .. Admitted.Select(call => (
            $"a lazy operand over a pure root with lambda literals moves behind calls: {call}",
            (Action)(() => RequireMoves(call, true)))),
        .. Refused.Select(call => (
            $"a lazy operand or a lead that can fail with another name than source does not move: {call}",
            (Action)(() => RequireMoves(call, false)))),
        .. Characterized.Select(call => (
            $"a lazy operand with an argument or a root that does not move stays refused: {call}",
            (Action)(() => RequireMoves(call, false)))),
        ("a Concat operand of a type that the helper cannot name is refused by the plan reader", HiddenOperand),
        .. SetOperands.Select(call => (
            $"an operand built from a local that can run user code is not read as a plan behind a Concat: {call}",
            (Action)(() => RequireNotRead(call)))),
    ];

    internal static (InvocationExpressionSyntax Root, Compilations.Result Compilation) Compile(string call) =>
        Compile(call, Parameters);

    private static (InvocationExpressionSyntax Root, Compilations.Result Compilation) Compile(
        string call, string parameters)
    {
        var compilation = Compilations.Of($$"""
            {{Types}}
            public static object M({{parameters}}) => {{call}};
            }
            """);
        var root = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.ToString() == call);
        return (root, compilation);
    }

    private static void RequireMoves(string call, bool moves)
    {
        var (root, compilation) = Compile(call);
        Harness.Require(ConcatOperands.StepsMove(StepsOf(root), compilation.Model) == moves,
            call + " was misjudged: expected " + (moves ? "to move" : "not to move"));
    }

    internal static List<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> StepsOf(
        InvocationExpressionSyntax root)
    {
        var steps = new List<(string, IReadOnlyList<ExpressionSyntax>)>();
        ExpressionSyntax? at = root;
        while (at is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } call)
        {
            var arguments = call.ArgumentList.Arguments.Select(x => x.Expression).ToList();
            var isStatic = member.Expression is IdentifierNameSyntax { Identifier.Text: "Enumerable" };
            steps.Insert(0, (member.Name.Identifier.Text, isStatic ? arguments.Skip(1).ToList() : arguments));
            at = isStatic ? arguments[0] : member.Expression;
        }
        return steps;
    }

    private static void RequireNotRead(string call)
    {
        var (root, compilation) = Compile(call);
        var outcome = PlanReader.Read(root, compilation.Model, new SiteId(7));
        Harness.Require(outcome is PlanOutOfScope, call + " was read as a plan");
    }

    private static void HiddenOperand()
    {
        var (root, compilation) = Compile("a.Concat(b).Concat(h).Count()", Parameters + ", Hidden h");
        var outcome = PlanReader.Read(root, compilation.Model, new SiteId(7));
        var named = outcome is PlanOutOfScope { Why: var why }
            && why.Contains("cannot be named", StringComparison.Ordinal);
        Harness.Require(named, "an operand of a private type was not refused for its type");
    }
}
