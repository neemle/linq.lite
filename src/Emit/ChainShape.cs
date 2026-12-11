using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed class ChainShape
{
    public const string CarrierName = "Carrier";
    public const string FreeSlotName = "t_free";
    public const string SourceFieldName = "_source";
    public const string ItemsName = "items";

    public ChainShape(ChainPlan plan)
    {
        Plan = plan;
    }

    public ChainPlan Plan { get; }

    public int TerminalIndex => Plan.Stages.Length;

    public bool IsGeneric => Plan.TypeParameters.Length > 0;

    public IEnumerable<TypeParameter> TypeParameters => Plan.TypeParameters;

    public string ElementText(int position) => position == 0 ? Plan.ElementType : Plan.Stages[position - 1].ResultElementType;

    public CsType Element(int position) => TypeText.Parse(ElementText(position));

    public CsType Sequence(int position) => Cs.Generic("IEnumerable", Element(position));

    public CsType Delegate(int stage) => TypeText.Parse(Plan.Stages[stage].ArgumentType);

    public bool IteratesSpan => Plan.Root == RootKind.List && Plan.Terminal.Kind != TerminalKind.Sum;

    public CsType Root => Plan.Root == RootKind.List
        ? Cs.Generic("global::System.Collections.Generic.List", Element(0))
        : Cs.Array(Element(0));

    public CsType Carrier => IsGeneric
        ? Cs.Generic(CarrierName, [.. TypeParameters.Select(p => Cs.TypeParameter(p.Name))])
        : Cs.Type(CarrierName);

    public CsExpression CarrierQualifier => IsGeneric
        ? NodeFactory.GenericName(CarrierName, TypeParameters.Select(p => Cs.TypeParameter(p.Name)))
        : Cs.Id(CarrierName);

    public CsExpression FreeSlot => CarrierQualifier.Member(FreeSlotName);

    public IEnumerable<string> DistinctElementTexts => Enumerable.Range(0, TerminalIndex + 1).Select(ElementText).Distinct();

    public string Name(int stage) => Plan.Stages[stage].Operator.ToString();

    public string Local(int stage) => char.ToLowerInvariant(Name(stage)[0]) + Name(stage)[1..] + stage;

    public string Field(int stage) => "_" + Local(stage);

    public string Method(int stage) => Name(stage) + stage;

    public string TerminalMethod => Plan.Terminal.Kind.ToString() + TerminalIndex;

    public string Accumulator => char.ToLowerInvariant(Plan.Terminal.Kind.ToString()[0]) + Plan.Terminal.Kind.ToString()[1..];

    public string ArgumentName(int stage) => Plan.Stages[stage].Operator == OperatorKind.Where ? "predicate" : "selector";
}
