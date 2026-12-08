using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private CsExpression Lower(Expr expression) => expression switch
    {
        LocalRef local => Cs.Id(LocalName(local.Local)),
        ParameterRef parameter => Cs.Id(parameterNames[parameter.Parameter.Id]),
        IntConst number => Cs.Literal(number.Value),
        BoolConst flag => Cs.Literal(flag.Value),
        NullConst => Cs.Literal(null),
        DefaultOf value => new CsExpression(ExpressionKind.Default, "", System.Array.Empty<CsExpression>()) { Type = Type(value.Type) },
        Binary binary => LowerBinary(binary),
        Unary unary => Cs.Unary(unary.Op == UnaryOp.Not ? CsOperator.Not : CsOperator.Negate, Lower(unary.Operand)),
        Conditional choice => new CsExpression(ExpressionKind.Conditional, "", new[] { Lower(choice.Condition), Lower(choice.WhenTrue), Lower(choice.WhenFalse) }),
        CallSlot call => Cs.Id(SlotName(call.Slot)).Call(call.Arguments.Select(Lower).ToArray()),
        SlotRef slot => Cs.Id(SlotName(slot.Slot)),
        ReadAt read => Index(read.Source, read.Index),
        ReadCount count => Lower(count.Source).Member(count.Kind == SourceKind.Array ? "Length" : "Count"),
        NewArray array => new CsExpression(ExpressionKind.Array, "", new[] { Lower(array.Length) }) { Type = Type(array.Element) },
        NewList list => LowerNewList(list),
        _ => throw new InvalidOperationException("the lowering has no case for the expression " + expression.ToString()),
    };

    private string SlotName(SlotId slot) =>
        slotNames.TryGetValue(slot.Value, out var name) ? name : throw new InvalidOperationException($"the slot {slot.Value} is not declared by the program");

    private CsExpression Index(Expr source, Expr index) => Index(Lower(source), Lower(index));

    private static CsExpression Index(CsExpression source, CsExpression index) => new(ExpressionKind.Index, "", new[] { source, index });

    private CsExpression LowerNewList(NewList list)
    {
        var arguments = list.Capacity == null ? System.Array.Empty<CsExpression>() : new[] { Lower(list.Capacity) };
        return new CsExpression(ExpressionKind.New, "", arguments) { Type = Cs.RawType($"global::System.Collections.Generic.List<{list.Element.Display}>") };
    }
}
