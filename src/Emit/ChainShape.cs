using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed class ChainShape
{
    public const string CarrierName = "Carrier";
    public const string SlotName = "slot";
    public const string SiteTag = "TSite";
    public const string SourceFieldName = "_source";
    public const string ItemsName = "items";

    private CsExpression? _siteSlot;
    private SizeOptForm? _form;
    private SizeOptMode? _sizeOptimised;
    private IReadOnlyCollection<int> _open = [];

    public ChainShape(ChainPlan plan)
    {
        Plan = plan;
        Groups = PartitionGroup.Of(plan);
        State = Folded(plan.Stages.Select(stage => stage.Operator));
    }

    public ChainPlan Plan { get; }

    public UnitState? State { get; private set; }

    // The forms this shape writes under the size-optimised System.Linq; null for the shape of the default one.
    public SizeOptTree? Choices { get; private set; }

    public bool Compact => _form is not null;

    public SizeOptMode SizeOptimised => _sizeOptimised ??= SizeOptMode.Of(this);

    private UnitAnswer? Answer => _form is { } form
        ? form.Answer(Plan.Root, Plan.Terminal.Kind)
        : State?.Cell(Plan.Terminal.Kind);

    public TerminalEmission? Emission => Answer?.Emission;

    public WalkForm? Walk => Answer?.Walk;

    public bool CheapLength => Emission == TerminalEmission.AnyCheapLength;

    public bool IsWindow => _form?.Built.IsWindow
        ?? State?.Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;

    public bool IsSelectWindow => _form is { } form
        ? form.Built.Kind == SizeOptKind.IListSkipTakeSelect
        : State?.Kind == UnitKind.IListSkipTakeSelect;

    public bool WalksWindow => _form?.Built.OverWindow ?? State?.Window is not null;

    public bool IsSkipTake => _form is { } form
        ? form.Built.Kind == SizeOptKind.IEnumerableSkipTake
        : State?.Kind == UnitKind.IEnumerableSkipTake;

    public bool IsIteratorSelect => !Compact && State?.Kind == UnitKind.IteratorSelect;

    internal IReadOnlyList<PartitionGroup> Groups { get; private set; }

    internal PartitionGroup? WindowGroup => Groups.FirstOrDefault(group => group.Window);

    internal IEnumerable<PartitionGroup> SkipTakeGroups => Groups.Where(group => !group.Window);

    internal SkipTree DeadSkips => SkipTree.Of(Plan.Root, [.. Plan.Stages.Select(stage => stage.Operator)]);

    public ChainShape Under(SizeOptTree tree, IReadOnlyCollection<int> open)
    {
        var copy = In(tree.Forms.First());
        copy.Choices = tree;
        copy._open = open;
        return copy;
    }

    // A Skip this shape has to test for elements left: its link handed the chain on without a test.
    public bool Tests(int stage) => _open.Contains(stage);

    public ChainShape In(SizeOptForm form)
    {
        var copy = (ChainShape)MemberwiseClone();
        copy._form = form;
        copy.Groups = form.Groups;
        return copy;
    }

    public ChainShape Without(IEnumerable<int> stages)
    {
        if (_form is { } form)
        {
            return In(form.Without(Plan, stages));
        }

        var copy = (ChainShape)MemberwiseClone();
        copy.Groups =
        [
            .. Groups.Select(group => group with { Links = [.. group.Links.Except(stages)] })
                .Where(group => group.Links.Count > 0),
        ];
        copy.State = copy.Folded(Enumerable.Range(0, Plan.Stages.Length)
            .Where(stage => !Counted(stage) || copy.Groups.Any(group => group.Links.Contains(stage)))
            .Select(stage => Plan.Stages[stage].Operator));
        return copy;
    }

    public ChainShape Source() => Without(Groups[^1].Links);

    internal PartitionGroup GroupOf(int stage) => Groups.First(group => group.Links.Contains(stage));

    public bool HasCounts => Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Count);

    public bool Counted(int stage) => IsCount(Plan.Stages[stage]);

    public bool IsDelegate(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Delegate;

    public bool IsSequence(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Sequence;

    public bool Wraps => Plan.Stages.Any(stage => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence);

    public bool LeavesAtTheLink => Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Sequence)
        || (Wraps && Plan.Root == RootKind.List);

    public bool LeavesIndexedLists => Plan.Root == RootKind.List
        && Plan.Stages.Take(1).Any(stage => OperatorTraits.Indexed(stage.Operator));

    public bool MayCollapse(int stage) => EdgeAt(stage) is { MayCollapse: true };

    public int Cut => _form?.Cut ?? Array.FindLastIndex(
        Plan.Stages.ToArray(),
        stage => OperatorTraits.Filters(stage.Operator) || OperatorTraits.Indexed(stage.Operator)) + 1;

    public IReadOnlyList<int> Undecided => _form?.Undecided ?? [];

    public int TrailingCut => Enumerable.Range(Groups[^1].Position, Stages - Groups[^1].Position)
        .Where(stage => OperatorTraits.Maps(Plan.Stages[stage].Operator))
        .DefaultIfEmpty(Stages)
        .First();

    public string LengthMember => Plan.Root == RootKind.List && !IteratesSpan ? "Count" : "Length";

    // Count answers from the root's length alone, so its item is evaluated at the call and kept nowhere.
    public bool Holds(int stage) => Plan.Stages[stage].ArgumentKind != ArgumentKind.Item
        || Emission != TerminalEmission.WrappedCount;

    public IEnumerable<int> LoadedStages =>
        Enumerable.Range(0, Stages).Where(stage => Compact || Counted(stage) || IsSequence(stage)
            || !(CheapLength || Emission == TerminalEmission.WrappedCount));

    public string ClassName { get; init; } = CarrierName;

    public IReadOnlyList<string> Parameters { get; init; } = [];

    public IReadOnlyList<string>? Implemented { get; init; }

    public IReadOnlyList<string>? Signatures { get; init; }

    public ChainShape? Prefix { get; init; }

    public bool ThroughInterface { get; init; }

    public bool Stepped { get; init; }

    public Terminal? Declared { get; init; }

    public Terminal Signature => Declared ?? Plan.Terminal;

    public bool DefersSelector =>
        Declared is not null && TerminalForms.Result(Plan.Terminal.Kind) == ResultForm.Selected;

    public bool HoldsTheCursor => Stepped && ThroughInterface;

    public bool PerSite { get; init; }

    public bool Steps { get; init; }

    public int Level { get; init; } = 1;

    public int LevelStage { get; init; } = -1;

    public LevelKind Kind { get; init; }

    public int FirstSelect { get; init; } = -1;

    public ChainShape? Next { get; init; }

    public IReadOnlyList<ChainShape> Carriers { get; init; } = [];

    public int FirstStage { get; init; }

    public bool Layered => FirstSelect >= 0;

    public bool Linked => Carriers.Any(carrier => carrier.Level > 1 && carrier.Kind == LevelKind.Select);

    public ChainShape RootLevel => Carriers.Count > 0 ? Carriers[0] : this;

    public IReadOnlyList<ChainShape> Objects => Carriers.Count > 0 ? Carriers : [this];

    public int HolderLevel(int stage) => Carriers.Count == 0
        ? 1
        : Carriers.Last(carrier => carrier.FirstStage <= stage).Level;

    public ChainShape ObjectOf(int stage) => Prefix is { } prefix && stage < prefix.Stages
        ? prefix.ObjectOf(stage)
        : Objects.Last(carrier => carrier.FirstStage <= stage);

    public int StageCount { get; init; } = -1;

    public int Stages => StageCount < 0 ? Plan.Stages.Length : StageCount;

    public int TerminalIndex => Plan.Stages.Length;

    public bool IsGeneric => Parameters.Count > 0;

    public IEnumerable<string> ImplementedTexts => Implemented ?? DistinctElementTexts;

    public ChainShape AtSite(CsExpression slot)
    {
        var shape = (ChainShape)MemberwiseClone();
        shape._siteSlot = slot;
        return shape;
    }

    public string ElementText(int position) =>
        position == 0 ? Plan.ElementType : Plan.Stages[position - 1].ResultElementType;

    public string SignatureText(int position) => Signatures?[position] ?? ElementText(position);

    public CsType Element(int position) => TypeText.Parse(ElementText(position));

    public CsType Sequence(int position) => Cs.Generic("IEnumerable", Element(position));

    public IEnumerable<TerminalArgument> CheckedArguments => Plan.Terminal.Arguments
        .Zip(TerminalSignature.Arguments, (argument, row) => (argument, row.Checked))
        .Where(pair => pair.Checked)
        .Select(pair => pair.argument);

    public CsType TerminalSequence => Signature.SourceElement is { } source
        ? Cs.Generic("IEnumerable", TypeText.Parse(source))
        : Sequence(TerminalIndex);

    public CsType SignatureSequence(int position) =>
        Cs.Generic("IEnumerable", TypeText.Parse(SignatureText(position)));

    public CsType Delegate(int stage) => TypeText.Parse(Plan.Stages[stage].ArgumentType);

    public CsType SignatureDelegate(int stage) =>
        Signatures is null || Counted(stage) ? Delegate(stage) : TypeText.Parse(SignatureDelegateText(stage));

    public CsType SignatureArgument(int stage) =>
        IsSequence(stage) ? SignatureSequence(stage) : SignatureDelegate(stage);

    public bool NeedsCast(int stage) =>
        Signatures is not null && !Counted(stage) && ElementText(stage + 1) != SignatureText(stage + 1);

    public IEnumerable<string> StageParameters(int stage) =>
        IsGeneric ? new[] { SignatureText(stage), SignatureText(stage + 1) }.Distinct() : [];

    public IEnumerable<string> TerminalParameters => IsGeneric && !TerminalForms.OverInt(Plan.Terminal.Kind)
        ? [SignatureText(TerminalIndex), .. TerminalSignature.TypeParameters]
        : [];

    public bool IteratesSpan => Walk == WalkForm.Span;

    public bool ReadsByIndex => Walk == WalkForm.Index;

    public CsType Root => Plan.Root == RootKind.List
        ? Cs.Generic("global::System.Collections.Generic.List", Element(0))
        : Cs.Array(Element(0));

    // A List<T> subclass never reaches a compact shape, so its reads need no interface.
    public CsType Items => WalksWindow && Plan.Root == RootKind.List && !Compact
        ? Cs.Generic("global::System.Collections.Generic.IList", Element(0))
        : Root;

    public CsType Carrier => IsGeneric
        ? Cs.Generic(ClassName, [.. Parameters.Select(Cs.TypeParameter)])
        : Cs.Type(ClassName);

    public CsExpression CarrierQualifier => IsGeneric
        ? NodeFactory.GenericName(ClassName, Parameters.Select(Cs.TypeParameter))
        : Cs.Id(ClassName);

    public CsExpression TakeSlot => PerSite ? CarrierQualifier.Member(SlotStripes.Take).Call() : Cs.Id(SlotName);

    public CsExpression PutSlot =>
        _siteSlot ?? (PerSite ? CarrierQualifier.Member(SlotStripes.Put).Call() : Cs.Id(SlotName));

    public CsExpression RootPutSlot => _siteSlot ?? RootLevel.PutSlot;

    public bool OwnFrame => !PerSite && !Compact && TerminalForms.OwnFrame(Plan.Terminal.Kind);

    public IEnumerable<string> DistinctElementTexts =>
        Enumerable.Range(0, TerminalIndex + 1).Select(ElementText).DistinctBy(TypeText.RunTimeType);

    public string Method(int stage) => OperatorName(stage) + stage;

    public string Local(int stage) => char.ToLowerInvariant(OperatorName(stage)[0]) + OperatorName(stage)[1..] + stage;

    public string Field(int stage) => "_" + Local(stage);

    public string TerminalMethod => Plan.Terminal.Kind.ToString() + TerminalIndex + Suffix;

    public string Suffix => Compact ? nameof(Compact) : string.Empty;

    public string Accumulator => char.ToLowerInvariant(Plan.Terminal.Kind.ToString()[0])
        + Plan.Terminal.Kind.ToString()[1..];

    public string SourceName(int stage) => IsSequence(stage) ? "first" : "source";

    public string ArgumentName(int stage) => Counted(stage) ? "count"
        : IsSequence(stage) ? "second"
        : !IsDelegate(stage) ? "element"
        : OperatorTraits.Filters(Plan.Stages[stage].Operator) ? "predicate"
        : "selector";

    private static bool IsCount(Stage stage) => stage.ArgumentKind == ArgumentKind.Count;

    private UnitEdge? EdgeAt(int stage) => Plan.Stages.Take(stage)
        .Aggregate(UnitTable.Start(Plan.Root), (state, link) => state.Next(link.Operator)!)
        .Edge(Plan.Stages[stage].Operator);

    private UnitState? Folded(IEnumerable<OperatorKind> operators) =>
        UnitTable.Walk(Plan.Root, operators, Plan.Terminal.Kind).State;

    private FormSignature TerminalSignature => FormSignatures.Of(TerminalForms.Argument(Plan.Terminal.Kind));

    private string OperatorName(int stage) => Plan.Stages[stage].Operator.ToString();

    private string SignatureDelegateText(int stage) => FormSignatures.Link(
        Plan.Stages[stage].Operator,
        SignatureText(stage),
        OperatorTraits.Filters(Plan.Stages[stage].Operator) ? "bool" : SignatureText(stage + 1));
}
