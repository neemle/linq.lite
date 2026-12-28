using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The parts of a stepped chain that adds elements: its carrier keeps the part it stands in and the place there.
internal static class SteppedParts
{
    private const string Part = "_part";
    private const string At = "_at";
    private const string Operand = "_operand";
    private const string Added = "added";

    public static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape) => Kept(shape)
        .Aggregate(type, (fields, field) => fields.Field(field.Type, field.Name).Internal().End());

    public static IEnumerable<CsStatement> Cleared(ChainShape shape, CsExpression chain) => Kept(shape)
        .Select(field => field.Counts
            ? Cs.Statement(Cs.Assign(chain.Member(field.Name), Cs.Literal(0)))
            : Closed(chain.Member(field.Name)));

    private static CsStatement Closed(CsExpression held) => Cs.If(
        Cs.Binary(CsOperator.NotEqual, held, Cs.Literal(null)),
        Cs.Body(
            Cs.Statement(held.Member("Dispose").Call()),
            Cs.Statement(Cs.Assign(held, Cs.Literal(null)))));

    public static CsStatement[] Over(ChainShape shape, CsStatement[] root) =>
    [
        .. Segment.Of(shape.Plan).Select((segment, at) => Cs.If(
            Cs.Binary(CsOperator.Equal, Held(Part), Cs.Literal(at)),
            Cs.Body([.. Standing(shape, segment, at + 1, root)]))),
    ];

    private static IEnumerable<CsStatement> Standing(ChainShape shape, Segment segment, int next, CsStatement[] root)
    {
        var passed = Cs.Statement(Cs.Assign(Held(Part), Cs.Literal(next)));
        if (segment.Link is not { } link)
        {
            return [.. root, passed];
        }

        var left = SkipTakeLoop.Left(shape, link);
        if (!shape.IsSequence(link))
        {
            var once = Cs.DoWhile(Run(shape, link, Cs.Id(shape.Local(link))), Cs.Literal(false));
            return [passed, left is null ? once : Cs.If(left, Cs.Body(once))];
        }

        return IsList(shape, link)
            ? [.. Enumerated(shape, link, left), passed]
            : [Indexed(shape, link, left), passed];
    }

    private static CsStatement Indexed(ChainShape shape, int link, CsExpression? left)
    {
        var operand = Cs.Id(shape.Local(link));
        var at = Held(At + link);
        var inside = Cs.Binary(CsOperator.LessThan, at, operand.Member("Length"));
        var read = NodeFactory.Index(operand, Arithmetic.Taken(at));
        return Cs.While(FusedLoop.Limited(left, inside), Run(shape, link, read));
    }

    private static CsStatement[] Enumerated(ChainShape shape, int link, CsExpression? left)
    {
        var held = Held(Operand + link);
        var sequence = Cs.Generic("global::System.Collections.Generic.IEnumerable", shape.Element(link));
        var opened = NodeFactory.Cast(sequence, Cs.Id(shape.Local(link))).Member("GetEnumerator").Call();
        var enumerator = Cs.Id(Added + "At" + link);
        var type = Cs.Generic("global::System.Collections.Generic.IEnumerator", shape.Element(link));
        return
        [
            Cs.Local(type, Added + "At" + link, Cs.Binary(CsOperator.Coalesce, held, opened)),
            Cs.Statement(Cs.Assign(held, enumerator)),
            Cs.While(
                FusedLoop.Limited(left, enumerator.Member("MoveNext").Call()),
                Run(shape, link, enumerator.Member("Current"))),
            Cs.Statement(enumerator.Member("Dispose").Call()),
            Cs.Statement(Cs.Assign(held, Cs.Literal(null))),
        ];
    }

    private static CsBody Run(ChainShape shape, int link, CsExpression element)
    {
        var body = new List<CsStatement> { Cs.Local(shape.Element(link + 1), Added + link, element) };
        var value = FusedLoop.Between(shape, (link + 1)..shape.Stages, Added + link, false, body);
        return Cs.Body([.. body, SteppedForm.Handed(value)]);
    }

    private static IEnumerable<(CsType Type, string Name, bool Counts)> Kept(ChainShape shape)
    {
        if (!shape.Wraps)
        {
            yield break;
        }

        yield return (Cs.Type("int"), Part, true);
        foreach (var link in Enumerable.Range(0, shape.Plan.Stages.Length).Where(shape.IsSequence))
        {
            var held = Cs.Generic("global::System.Collections.Generic.IEnumerator", shape.Element(link));
            yield return IsList(shape, link)
                ? (Cs.Nullable(held), Operand + link, false)
                : (Cs.Type("int"), At + link, true);
        }
    }

    private static CsExpression Held(string field) => Cs.Id(TerminalBuilder.Chain).Member(field);

    private static bool IsList(ChainShape shape, int link) => shape.Plan.Stages[link].OperandRoot == RootKind.List;
}
