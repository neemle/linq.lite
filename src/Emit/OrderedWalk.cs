using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminals System.Linq answers by enumerating the ordered iterator: sort, then element by element.
internal static class OrderedWalk
{
    private const string Rank = "rank";

    private const string Made = "made";

    private const string Builder = "builder";

    private const string Counted = "counted";

    private const string Seen = "seen";

    private const string Best = "best";

    private const string Left = "left";

    private static readonly Dictionary<TerminalKind, Func<OrderedBody, IEnumerable<CsStatement>>> Read = new()
    {
        { TerminalKind.Count, Counting },
        { TerminalKind.CountPredicate, Counting },
        { TerminalKind.ToArray, Built },
        { TerminalKind.ToList, Built },
        { TerminalKind.ElementAt, At },
        { TerminalKind.ElementAtOrDefault, At },
        { TerminalKind.Last, body => Last(body, null) },
        { TerminalKind.LastOrDefault, body => Last(body, null) },
        { TerminalKind.LastPredicate, body => Last(body, body.Argument) },
        { TerminalKind.LastOrDefaultPredicate, body => Last(body, body.Argument) },
    };

    public static IEnumerable<CsStatement> Statements(OrderedBody body) =>
        Read.TryGetValue(body.Kind, out var read) ? read(body) : Leaving(body);

    // The sorted walk, each element behind the Selects and Wheres of the chain handed to `action`.
    private static CsStatement Walked(
        OrderedBody body,
        Func<CsStatement, CsStatement> wrapped,
        Func<CsExpression, IEnumerable<CsStatement>> action)
    {
        var total = Cs.Id(OrderedSource.Count);
        var rank = Cs.Id(Rank);
        var read = Cs.Local(body.Plan.Element, FusedLoop.Item, OrderedSort.At(body, rank));
        var loop = OrderedSource.Counted(Rank, total, [read, .. body.Selected(FusedLoop.Item, action)]);
        CsStatement[] sorted = [.. OrderedSort.Whole(body), wrapped(loop)];
        return OrderedSort.Sorting(
        [
            .. OrderedSort.Collected(body.Plan),
            Cs.If(Cs.Binary(CsOperator.GreaterThan, total, Cs.Literal(0)), Cs.Body(sorted)),
        ]);
    }

    private static CsStatement Walked(OrderedBody body, Func<CsExpression, IEnumerable<CsStatement>> action) =>
        Walked(body, loop => loop, action);

    private static IEnumerable<CsStatement> Guarded(CsExpression? predicate, CsExpression value) => predicate is null
        ? []
        : [Cs.If(Cs.Unary(CsOperator.Not, predicate.Call(value)), Cs.Body(Cs.Continue()))];

    private static IEnumerable<CsStatement> Counting(OrderedBody body)
    {
        var counted = Cs.Id(Counted);
        var predicate = body.Kind == TerminalKind.CountPredicate ? body.Argument : null;
        var more = NodeFactory.Checked(Cs.Binary(CsOperator.Add, counted, Cs.Literal(1)));
        yield return Cs.Var(Counted, Cs.Literal(0));
        yield return Walked(
            body, value => [.. Guarded(predicate, value), Cs.Statement(Cs.Assign(counted, more))]);
        foreach (var statement in body.Exit.Answer(counted))
        {
            yield return statement;
        }
    }

    // Any, All, First and Contains leave at the element that decides.
    private static IEnumerable<CsStatement> Leaving(OrderedBody body) =>
        [Walked(body, value => Decided(body, value)), .. body.Exit.Missing];

    private static IEnumerable<CsStatement> Decided(OrderedBody body, CsExpression value)
    {
        CsStatement[] Answer(CsExpression answer) => [.. body.Exit.Answer(answer)];
        switch (body.Kind)
        {
            case TerminalKind.AnyPredicate:
                return [Cs.If(body.Argument.Call(value), Cs.Body(Answer(Cs.Literal(true))))];
            case TerminalKind.AllPredicate:
                var fails = Cs.Unary(CsOperator.Not, body.Argument.Call(value));
                return [Cs.If(fails, Cs.Body(Answer(Cs.Literal(false))))];
            case TerminalKind.Any:
                return Answer(Cs.Literal(true));
            case TerminalKind.Contains:
                return [Cs.If(Equal(body, value), Cs.Body(Answer(Cs.Literal(true))))];
            case TerminalKind.FirstPredicate or TerminalKind.FirstOrDefaultPredicate:
                return [Cs.If(body.Argument.Call(value), Cs.Body(Answer(value)))];
            default:
                return Answer(value);
        }
    }

    private static CsExpression Equal(OrderedBody body, CsExpression value) => NodeFactory
        .TypeReference(Cs.Generic("global::System.Collections.Generic.EqualityComparer", body.Plan.Result))
        .Member("Default")
        .Member("Equals")
        .Call(value, body.Argument);

    private static IEnumerable<CsStatement> Last(OrderedBody body, CsExpression? predicate)
    {
        var seen = Cs.Id(Seen);
        var best = Cs.Id(Best);
        yield return Cs.Var(Seen, Cs.Literal(false));
        yield return Cs.Local(body.Plan.Result, Best, NodeFactory.NullForgiving(NodeFactory.Default()));
        yield return Walked(body, value =>
        [
            .. Guarded(predicate, value),
            Cs.Statement(Cs.Assign(seen, Cs.Literal(true))),
            Cs.Statement(Cs.Assign(best, value)),
        ]);
        yield return Cs.If(seen, Cs.Body([.. body.Exit.Answer(best)]));
        foreach (var statement in body.Exit.Missing)
        {
            yield return statement;
        }
    }

    // A negative index asks the source for nothing.
    private static IEnumerable<CsStatement> At(OrderedBody body)
    {
        var left = Cs.Id(Left);
        var walked = Walked(body, value =>
        [
            Cs.If(Cs.Binary(CsOperator.Equal, left, Cs.Literal(0)), Cs.Body([.. body.Exit.Answer(value)])),
            Cs.Statement(Arithmetic.Previous(left)),
        ]);
        var asked = Cs.Binary(CsOperator.GreaterThanOrEqual, body.Argument, Cs.Literal(0));
        return
        [
            Cs.If(asked, Cs.Body(Cs.Var(Left, body.Argument), walked)),
            .. body.Exit.Missing,
        ];
    }

    private static IEnumerable<CsStatement> Built(OrderedBody body)
    {
        var listed = body.Kind == TerminalKind.ToList;
        var finish = listed ? "ToList" : "ToArray";
        var type = listed
            ? Cs.Generic("global::System.Collections.Generic.List", body.Plan.Result)
            : Cs.Array(body.Plan.Result);
        var builder = Cs.Id(Builder);
        var total = Cs.Id(OrderedSource.Count);
        var rank = Cs.Id(Rank);
        var read = Cs.Local(body.Plan.Element, FusedLoop.Item, OrderedSort.At(body, rank));
        var added = body.Selected(FusedLoop.Item, value =>
            [Cs.Local(body.Plan.Result, "added", value), BuilderCalls.Add(builder, Cs.Id("added"))]);
        var loop = OrderedSource.Counted(Rank, total, [read, .. added]);
        var sorted = Cs.If(
            Cs.Binary(CsOperator.GreaterThan, total, Cs.Literal(0)), Cs.Body([.. OrderedSort.Whole(body), loop]));
        yield return Cs.Local(type, Made, NodeFactory.NullForgiving(Cs.Literal(null)));
        yield return OrderedSort.Sorting(
        [
            .. OrderedSort.Collected(body.Plan),
            OrderedSource.Filled(body.Plan.Result, sorted, Made, finish),
        ]);
        foreach (var statement in body.Exit.Answer(Cs.Id(Made)))
        {
            yield return statement;
        }
    }
}
