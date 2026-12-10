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
        // -2147483648 is the negation of a long literal in C#, which would turn the arithmetic around it into long arithmetic.
        IntConst { Value: int.MinValue } => Cs.RawExpression("int.MinValue"),
        IntConst number => Cs.Literal(number.Value),
        BoolConst flag => Cs.Literal(flag.Value),
        NullConst => Cs.Literal(null),
        DefaultItem item => new CsExpression(ExpressionKind.Default, "", System.Array.Empty<CsExpression>()) { Type = Type(item.Type) },
        DefaultOf value => new CsExpression(ExpressionKind.Default, "", System.Array.Empty<CsExpression>()) { Type = Type(value.Type) },
        Binary binary => LowerBinary(binary),
        ConvertTo conversion => new CsExpression(ExpressionKind.Cast, "", new[] { Lower(conversion.Value) }) { Type = Type(conversion.To) },
        CompareBy compare => Lower(compare.Comparer).Member("Compare").Call(Lower(compare.Left), Lower(compare.Right)),
        ComparerOr comparer => LowerComparer(comparer),
        CollectionContains contains => Lower(contains.Collection).Member("Contains").Call(Lower(contains.Value)),
        EqualsBy equal => Lower(equal.Comparer).Member("Equals").Call(Lower(equal.Left), Lower(equal.Right)),
        AsType asType => new CsExpression(ExpressionKind.As, "", new[] { Lower(asType.Value) }) { Type = Type(asType.Type) },
        GetEnumeratorOf enumerator => new CsExpression(ExpressionKind.Parenthesized, "", new[] { new CsExpression(ExpressionKind.Cast, "", new[] { Lower(enumerator.Source) }) { Type = Cs.RawType($"global::System.Collections.Generic.IEnumerable<{enumerator.Element.Display}>") } }).Member("GetEnumerator").Call(),
        SetCapacity capacity => Cs.Id(LocalName(capacity.Set)).Member("EnsureCapacity").Call(Cs.Literal(0)),
        MoveNextOf next => Cs.Id(LocalName(next.Enumerator)).Member("MoveNext").Call(),
        CurrentOf current => Cs.Id(LocalName(current.Enumerator)).Member("Current"),
        NewHashSet set => new CsExpression(ExpressionKind.New, "", set.Comparer == null ? System.Array.Empty<CsExpression>() : new[] { Lower(set.Comparer) }) { Type = Cs.RawType($"global::System.Collections.Generic.HashSet<{set.Element.Display}>") },
        NewDictionary dictionary => new CsExpression(ExpressionKind.New, "", new[] { dictionary.Capacity, dictionary.Comparer }.Where(a => a != null).Select(a => Lower(a!)).ToArray()) { Type = Cs.RawType($"global::System.Collections.Generic.Dictionary<{dictionary.Key.Display}, {dictionary.Value.Display}>") },
        IsNull isNull => new CsExpression(ExpressionKind.Is, "", new[] { Lower(isNull.Value) }) { Pattern = isNull.Negated ? Cs.NotPattern(Cs.ConstantPattern(Cs.Literal(null))) : Cs.ConstantPattern(Cs.Literal(null)) },
        HasValue has => Lower(has.Value).Member("HasValue"),
        ValueOrDefault value => Lower(value.Value).Member("GetValueOrDefault").Call(),
        IsNaN nan => Cs.RawExpression(nan.Type.Display == "float" ? "global::System.Single.IsNaN" : "global::System.Double.IsNaN").Call(Lower(nan.Value)),
        Unary unary => Cs.Unary(unary.Op switch { UnaryOp.Not => CsOperator.Not, UnaryOp.Negate => CsOperator.Negate, _ => CsOperator.Complement }, Lower(unary.Operand)),
        Conditional choice => new CsExpression(ExpressionKind.Conditional, "", new[] { Lower(choice.Condition), Lower(choice.WhenTrue), Lower(choice.WhenFalse) }),
        CallSlot call => Cs.Id(SlotName(call.Slot)).Call(call.Arguments.Select(Lower).ToArray()),
        SlotRef slot => Cs.Id(SlotName(slot.Slot)),
        ReadAt read => Index(read.Source, read.Index),
        ReadCount count => Lower(count.Source).Member(count.Kind == SourceKind.Array ? "Length" : "Count"),
        NewArray array => new CsExpression(ExpressionKind.Array, "", new[] { Lower(array.Length) }) { Type = Type(array.Element) },
        NewList list => LowerNewList(list),
        NewListOf listOf => new CsExpression(ExpressionKind.New, "", new[] { new CsExpression(ExpressionKind.Cast, "", new[] { Lower(listOf.Source) }) { Type = Cs.RawType($"global::System.Collections.Generic.IEnumerable<{listOf.Element.Display}>") } }) { Type = Cs.RawType($"global::System.Collections.Generic.List<{listOf.Element.Display}>") },
        OneForNone one => LowerOneForNone(one),
        CallSink call => Cs.Id(LocalName(call.Function)).Call(Lower(call.Item)),
        EqDefault equal => Cs.RawExpression($"global::System.Collections.Generic.EqualityComparer<{equal.Type.Display}>.Default.Equals").Call(Lower(equal.Left), Lower(equal.Right)),
        EmptyArrayOf empty => Cs.RawExpression($"global::System.Array.Empty<{empty.Element.Display}>").Call(),
        ListAsSpan span => Cs.RawExpression("global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan").Call(Lower(span.List)),
        NewBuilder builder => new CsExpression(ExpressionKind.New, "", System.Array.Empty<CsExpression>()) { Type = Cs.RawType(RuntimeNames.ArrayBuilderOf(builder.Element.Display)) },
        BuilderToArray array => ToArrayOf(array),
        BuilderToList list => Cs.Id(LocalName(list.Builder)).Member("ToList").Call(),
        _ when IsVector(expression) => LowerVector(expression),
        _ => throw new InvalidOperationException("the lowering has no case for the expression " + expression.ToString()),
    };

    private CsExpression LowerComparer(ComparerOr comparer)
    {
        var standard = Cs.RawExpression($"global::System.Collections.Generic.{(comparer.Equality ? "EqualityComparer" : "Comparer")}<{comparer.Type.Display}>.Default");
        return comparer.Comparer == null ? standard : Cs.Binary(CsOperator.Coalesce, Lower(comparer.Comparer), standard);
    }

    private CsExpression ToArrayOf(BuilderToArray array)
    {
        var call = Cs.Id(LocalName(array.Builder)).Member("ToArray");
        return array.Extra == null ? call.Call() : call.Call(Lower(array.Extra));
    }

    private string SlotName(SlotId slot)
    {
        if (!slotNames.TryGetValue(slot.Value, out var name)) throw new InvalidOperationException($"the slot {slot.Value} is not declared by the program");
        usedSlots.Add(slot.Value);
        return name;
    }

    private CsExpression Index(Expr source, Expr index) => Index(Lower(source), Lower(index));

    private static CsExpression Index(CsExpression source, CsExpression index) => new(ExpressionKind.Index, "", new[] { source, index });

    // `count switch { 0 => 1, var named => named }`: the count is evaluated once; the pattern variable is the one place the name is declared.
    private CsExpression LowerOneForNone(OneForNone one)
    {
        var counted = Lower(one.Count);
        var name = NameOf(one.Name);
        return Cs.SwitchExpression(counted, Cs.Arm(Cs.ConstantPattern(Cs.Literal(0)), Cs.Literal(1), null), Cs.Arm(Cs.VarPattern(name), Cs.Id(name), null));
    }

    private CsExpression LowerNewList(NewList list)
    {
        var arguments = list.Capacity == null ? System.Array.Empty<CsExpression>() : new[] { Lower(list.Capacity) };
        return new CsExpression(ExpressionKind.New, "", arguments) { Type = Cs.RawType($"global::System.Collections.Generic.List<{list.Element.Display}>") };
    }
}
