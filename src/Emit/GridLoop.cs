using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An array through a span over its cells: in storage order and live, as its enumerator reads it.
internal static class GridLoop
{
    private const string Cells = "cells";
    private const string Position = "position";
    private const string Next = "next";
    private const string Matched = "matched";
    private const string Wrapped = "global::System.Nullable<";

    public static CsStatement[] Over(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var position = Cs.Id(Position);
        var inside = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Cells).Member("Length"));
        var more = left is null ? inside : Cs.Binary(CsOperator.AndAlso, left, inside);
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        return
        [
            Cs.Local(CellSpan(shape.Plan.Opening!), Cells, Span(shape.Plan.Opening!)),
            Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body(Read(shape, body))),
        ];
    }

    public static IEnumerable<CsStatement> ToArray(ChainShape shape, TerminalExit exit)
    {
        var array = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var slot = NodeFactory.Index(array, Arithmetic.Taken(Cs.Id(Next)));
        CsStatement[] none = shape.Stages == 0
            ? []
            : [Cs.If(
                Cs.Binary(CsOperator.Equal, Length(), Cs.Literal(0)),
                Cs.Body([.. exit.Answer(EmptyArray.Of(shape.ReadElement))]))];
        return
        [
            .. none,
            Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(shape.ReadElement, Length())),
            NodeFactory.Int(Next, Cs.Literal(0)),
            .. Filled(shape, value => Cs.Assign(slot, value)),
            .. exit.Answer(array),
        ];
    }

    public static IEnumerable<CsStatement> ToList(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, Length())),
            .. Filled(shape, value => list.Member("Add").Call(value)),
            .. exit.Answer(list),
        ];
    }

    public static IEnumerable<CsStatement> At(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var inside = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Length()));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, Value(shape, NodeFactory.Index(Cs.Id(Cells), index)));
        yield return Cs.If(inside, Cs.Body(
        [
            Cs.Local(CellSpan(shape.Plan.Opening!), Cells, Span(shape.Plan.Opening!)),
            read,
            .. exit.Answer(Cs.Id(FusedLoop.Item)),
        ]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Filled(ChainShape shape, Func<CsExpression, CsExpression> store)
    {
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(store(Cs.Id(last))));
        return FusedLoop.Over(shape, body);
    }

    private static CsExpression Length() => Cs.Id(ChainShape.ItemsName).Member("Length");

    private static CsStatement[] Read(ChainShape shape, List<CsStatement> body)
    {
        var cell = NodeFactory.Index(Cs.Id(Cells), Cs.Id(Position));
        if (!shape.Plan.Opening!.Filters)
        {
            return [Cs.Local(shape.Element(0), FusedLoop.Item, Value(shape, cell)), .. body];
        }

        var element = shape.ElementText(0);
        var underlying = Underlying(element);
        if (underlying == element)
        {
            var spelled = TypeSpelling.Leading(shape.Element(0));
            var found = NodeFactory.Is(cell, Cs.DeclarationPattern(spelled, FusedLoop.Item));
            return [Cs.If(found, Cs.Body([.. body]))];
        }

        var sought = TypeSpelling.Leading(TypeText.Parse(underlying));
        var tested = NodeFactory.Is(cell, Cs.DeclarationPattern(sought, Matched));
        var widened = Cs.Local(shape.Element(0), FusedLoop.Item, Cs.Id(Matched));
        return [Cs.If(tested, Cs.Body([widened, .. body]))];
    }

    private static string Underlying(string element) =>
        element.EndsWith('?') ? element[..^1]
        : element.StartsWith(Wrapped, StringComparison.Ordinal) && element.EndsWith('>') ? element[Wrapped.Length..^1]
        : element;

    public static CsExpression Value(ChainShape shape, CsExpression cell)
    {
        var read = NodeFactory.NullForgiving(cell);
        return shape.Plan.Opening!.Converts
            ? NodeFactory.Cast(shape.Element(0), NodeFactory.Cast(Cs.Type("object"), read))
            : read;
    }

    public static CsType CellSpan(SourceCall opening) =>
        Cs.Generic("global::System.ReadOnlySpan", TypeText.Parse(opening.Cell));

    public static CsExpression Span(SourceCall opening)
    {
        var marshal = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.MemoryMarshal"));
        var data = marshal.Member("GetArrayDataReference").Call(Cs.Id(ChainShape.ItemsName));
        if (opening.Vector)
        {
            return marshal.Member("CreateReadOnlySpan").Call(NodeFactory.Ref(data), Length());
        }

        var unsafely = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"));
        var typed = unsafely.Member("As") with
        {
            TypeArguments = new Values<CsType>([Cs.Type("byte"), TypeText.Parse(opening.Cell)]),
        };
        var first = typed.Call(NodeFactory.Ref(data));
        return marshal.Member("CreateReadOnlySpan").Call(NodeFactory.Ref(first), Length());
    }
}
