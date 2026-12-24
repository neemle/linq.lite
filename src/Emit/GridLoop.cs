using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A multi-dimensional array through a span over its cells: row by row and live, as its enumerator reads it.
internal static class GridLoop
{
    private const string Cells = "cells";
    private const string Position = "position";
    private const string Next = "next";

    public static CsStatement[] Over(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var position = Cs.Id(Position);
        var inside = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Cells).Member("Length"));
        var more = left is null ? inside : Cs.Binary(CsOperator.AndAlso, left, inside);
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        return
        [
            Cs.Var(Cells, Span(shape.Plan.Opening!)),
            Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body(Read(shape, body))),
        ];
    }

    public static IEnumerable<CsStatement> ToArray(ChainShape shape, TerminalExit exit)
    {
        var array = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var slot = NodeFactory.Index(array, Arithmetic.Taken(Cs.Id(Next)));
        // System.Linq answers a mapped grid without cells with the shared empty array, a bare one with a new array.
        CsStatement[] none = shape.Stages == 0
            ? []
            : [Cs.If(
                Cs.Binary(CsOperator.Equal, Length(), Cs.Literal(0)),
                Cs.Body([.. exit.Answer(EmptyArray.Of(shape.ReadElement))]))];
        return
        [
            .. none,
            Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(shape.ReadElement, Length())),
            Cs.Var(Next, Cs.Literal(0)),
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
            return [Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.NullForgiving(cell)), .. body];
        }

        var spelled = TypeSpelling.Leading(shape.Element(0));
        var found = NodeFactory.Is(cell, Cs.DeclarationPattern(spelled, FusedLoop.Item));
        return [Cs.If(found, Cs.Body([.. body]))];
    }

    private static CsExpression Span(SourceCall opening)
    {
        var marshal = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.MemoryMarshal"));
        var data = marshal.Member("GetArrayDataReference").Call(Cs.Id(ChainShape.ItemsName));
        var unsafely = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"));
        var typed = unsafely.Member("As") with
        {
            TypeArguments = new Values<CsType>([Cs.Type("byte"), TypeText.Parse(opening.Cell)]),
        };
        var first = typed.Call(NodeFactory.Ref(data));
        return marshal.Member("CreateReadOnlySpan").Call(NodeFactory.Ref(first), Length());
    }
}
