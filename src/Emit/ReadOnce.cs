using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An element read once is read where it is used: first-tier code keeps every local, a whole element of a large struct.
internal static class ReadOnce
{
    public static bool ByReference(CsNode node, string name) =>
        (node is CsExpression { ArgumentModifier: ArgumentModifier.Ref } && Uses(node, name) > 0)
        || node.Children.Any(child => ByReference(child, name));

    public static CsStatement[] Into(CsStatement read, IReadOnlyList<CsStatement> body)
    {
        var at = body.TakeWhile(statement => GoesOn(statement) && Uses(statement, read.Text) == 0).Count();
        var once = body.Sum(statement => Uses(statement, read.Text)) == 1
            && at < body.Count
            && !ByReference(body[at], read.Text)
            && body[at].Expression is { } first
            && Uses(first, read.Text) == 1
            && !Behind(first, read.Text);
        return once ? [.. body.Take(at), Placed(body[at], read), .. body.Skip(at + 1)] : [read, .. body];
    }

    public static CsStatement[] Stepping(CsStatement read, IReadOnlyList<CsStatement> body, bool yields)
    {
        var at = body.TakeWhile(statement => Passes(statement, read.Text, yields)).Count();
        if (at < body.Count && IsHit(body[at], read.Text)
            && body.Skip(at + 1).All(statement => Uses(statement, read.Text) == 0))
        {
            var hit = body[at] with { Body = Cs.Body(Stepping(read, [.. body[at].Body!.Statements], false)) };
            return [.. body.Take(at), hit, .. body.Skip(at + 1)];
        }

        return at < body.Count ? [.. body.Take(at), .. Into(read, [.. body.Skip(at)])] : [read, .. body];
    }

    // A read moved into the right operand of && would run behind what the left one calls.
    private static bool Behind(CsExpression expression, string name) =>
        (expression is { Kind: ExpressionKind.Binary, Operator: CsOperator.AndAlso }
            && Uses(expression.Arguments[1], name) > 0 && Calls(expression.Arguments[0]))
        || expression.Arguments.Any(one => Behind(one, name));

    private static bool Calls(CsExpression expression) =>
        expression.Kind == ExpressionKind.Invocation || expression.Arguments.Any(Calls);

    private static bool Passes(CsStatement statement, string name, bool yields) =>
        Uses(statement, name) == 0
        && !IsHit(statement, name)
        && (!yields || Last(statement) == StatementKind.Continue);

    private static bool IsHit(CsStatement statement, string name) =>
        statement is { Kind: StatementKind.If, Else: null }
        && Uses(statement.Expression!, name) == 0
        && Last(statement) is StatementKind.Return or StatementKind.Break;

    private static StatementKind? Last(CsStatement statement) => statement.Body?.Statements.LastOrDefault()?.Kind;

    private static bool GoesOn(CsStatement statement) => statement.Kind == StatementKind.Expression;

    private static CsStatement Placed(CsStatement statement, CsStatement read) =>
        statement with { Expression = Placed(statement.Expression!, read) };

    private static CsExpression Placed(CsExpression expression, CsStatement read) =>
        NodeFactory.IsName(expression, read.Text)
        ? read.Expression!
        : expression with
        {
            Arguments = new Values<CsExpression>([.. expression.Arguments.Select(one => Placed(one, read))]),
        };

    private static int Uses(CsNode node, string name) =>
        NodeFactory.IsName(node, name) ? 1 : node.Children.Sum(child => Uses(child, name));
}
