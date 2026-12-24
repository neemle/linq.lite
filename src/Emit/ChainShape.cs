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

    private ChainShape? _terminal;

    private bool _shares;

    private int _place = -1;

    private HashSet<int>? _uppersRead;

    public ChainShape(ChainPlan plan, ChainShape? upstream = null)
    {
        Plan = plan;
        Upstream = upstream;
        Groups = PartitionGroup.Of(plan);
        State = Folded(plan.Stages.Select(stage => stage.Operator));
        DeadSkips = SkipTree.Of(Start, [.. plan.Stages.Select(stage => stage.Operator)]);
    }

    public ChainPlan Plan { get; private set; }

    public ChainShape? Upstream { get; }

    public bool Pulled { get; init; }

    public UnitState? State { get; private set; }

    public TerminalEmission? Emission => State?.Answer(Plan.Terminal.Kind);

    public bool CheapLength => Emission == TerminalEmission.AnyCheapLength;

    public bool IsWindow => State?.Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;

    public bool IsSelectWindow => State?.Kind == UnitKind.IListSkipTakeSelect;

    public bool WalksWindow => State?.Window is not null;

    public bool IsSkipTake => State?.Kind == UnitKind.IEnumerableSkipTake;

    public bool IsIteratorSelect => State?.Kind == UnitKind.IteratorSelect;

    internal IReadOnlyList<PartitionGroup> Groups { get; private set; }

    internal PartitionGroup? WindowGroup => Groups.FirstOrDefault(group => group.Window);

    internal IEnumerable<PartitionGroup> SkipTakeGroups => Groups.Where(group => !group.Window);

    internal SkipTree? DeadSkips { get; }

    internal HashSet<int> UppersRead => _uppersRead ??= CountState.UppersRead(this);

    public ChainShape Without(IEnumerable<int> stages)
    {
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

    public ChainShape NamedAtTheTerminal(ChainPlan plan, IReadOnlyList<string> arguments)
    {
        var named = new List<ChainShape>();
        foreach (var carrier in Objects)
        {
            var copy = (ChainShape)carrier.MemberwiseClone();
            copy.Plan = plan;
            copy.Arguments = [.. arguments.Take(carrier.Parameters.Count)];
            copy.Carriers = named;
            named.Add(copy);
        }

        var shape = (ChainShape)MemberwiseClone();
        shape._terminal = named[^1];
        return shape;
    }

    internal ChainShape Sharing(UnitState state, bool cuts, int place)
    {
        var copy = (ChainShape)MemberwiseClone();
        copy._shares = true;
        copy._place = place;
        copy.State = state;
        copy.Groups = cuts ? [.. Groups.Where(group => !group.Window || state.Window is not null)] : [];
        return copy;
    }

    internal IReadOnlyList<SkipPlace> Places(PartitionGroup group) =>
        _shares ? SkipPlace.Of(Plan, group) : [new SkipPlace(group.Position, [], true)];

    public ChainShape Source() => !_shares
        ? Without(Groups[^1].Links)
        : Sharing(IsIteratorSelect ? State!.Source!.Source! : State!.Source!, true, -1).Behind(Groups[^1]);

    private ChainShape Behind(PartitionGroup last)
    {
        Groups = [.. Groups.Where(group => group != last)];
        return this;
    }

    internal PartitionGroup GroupOf(int stage) => Groups.First(group => group.Links.Contains(stage));

    public bool HasCounts => Plan.Stages.Any(IsCount) || Upstream is { HasCounts: true };

    public bool Counted(int stage) => IsCount(Plan.Stages[stage]);

    public bool IsDelegate(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Delegate;

    public bool IsSequence(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Sequence;

    public bool Wraps => Plan.Stages.Any(Adds);

    public bool OnlyMaps => Upstream is null && Plan.Stages.All(stage =>
        OperatorTraits.Maps(stage.Operator) && !OperatorTraits.Indexed(stage.Operator));

    public bool WrapsTheRoot => Plan.Stages.Take(1).Any(Adds);

    public bool LeavesAtTheLink => WrapsTheRoot && (Plan.Root == RootKind.List || IsSequence(0));

    public bool TakesReturned => LeavesIndexedLists || (Wraps && Plan.Stages.Length > 1)
        || Upstream is { TakesReturned: true };

    public bool LeavesIndexedLists => Upstream?.LeavesIndexedLists ?? (Plan.Root == RootKind.List
        && Plan.Stages.Take(1).Any(stage => OperatorTraits.Indexed(stage.Operator)));

    public bool MayCollapse(int stage) => EdgeAt(stage) is { MayCollapse: true };

    public int Cut => Array.FindLastIndex(
        Plan.Stages.ToArray(),
        stage => OperatorTraits.Filters(stage.Operator) || OperatorTraits.Indexed(stage.Operator)) + 1;

    public int TrailingCut => Enumerable.Range(Trailing, Stages - Trailing)
        .Where(stage => OperatorTraits.Maps(Plan.Stages[stage].Operator))
        .DefaultIfEmpty(Stages)
        .First();

    private int Trailing => _place < 0 ? Groups[^1].Position : _place;

    public string LengthMember => Plan.Root == RootKind.List && !IteratesSpan ? "Count" : "Length";

    // Count answers from the root's length alone, so its item is evaluated at the call and kept nowhere.
    public bool Holds(int stage) => Plan.Stages[stage].ArgumentKind != ArgumentKind.Item
        || Emission != TerminalEmission.WrappedCount;

    public IEnumerable<int> LoadedStages =>
        Enumerable.Range(0, Stages).Where(stage => IsSequence(stage)
            || (!Counted(stage) && !(CheapLength || Emission == TerminalEmission.WrappedCount)));

    public string ClassName { get; init; } = CarrierName;

    public IReadOnlyList<string> Parameters { get; init; } = [];

    public IReadOnlyList<string>? Arguments { get; private set; }

    public ChainShape AtTheTerminal => _terminal ?? this;

    public bool NamesItsCarrier => Arguments is not null || _terminal is not null;

    public IReadOnlyList<string>? Implemented { get; init; }

    public IReadOnlyList<string>? Signatures { get; init; }

    public ChainShape? Prefix { get; init; }

    public bool ThroughInterface { get; init; }

    public bool Stepped { get; init; }

    public Terminal? Declared { get; init; }

    public Terminal Signature => Declared ?? Plan.Terminal;

    public bool HoldsTheCursor => Stepped && ThroughInterface;

    public bool PerSite { get; init; }

    public bool Steps { get; init; }

    public int Level { get; init; } = 1;

    public int LevelStage { get; init; } = -1;

    public LevelKind Kind { get; init; }

    public int FirstSelect { get; init; } = -1;

    public ChainShape? Next { get; init; }

    public IReadOnlyList<ChainShape> Carriers { get; set; } = [];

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
        Signatures is null || Counted(stage) ? Delegate(stage)
        : IsDelegate(stage) ? TypeText.Parse(SignatureDelegateText(stage))
        : TypeText.Parse(SignatureText(stage));

    public CsType SignatureArgument(int stage) =>
        IsSequence(stage) ? SignatureSequence(stage) : SignatureDelegate(stage);

    public bool NeedsCast(int stage) =>
        Signatures is not null && !Counted(stage) && ElementText(stage + 1) != SignatureText(stage + 1);

    public IEnumerable<string> StageParameters(int stage) =>
        IsGeneric ? new[] { SignatureText(stage), SignatureText(stage + 1) }.Distinct() : [];

    public IEnumerable<string> TerminalParameters => IsGeneric && !TerminalForms.OverInt(Plan.Terminal.Kind)
        ? [SignatureText(TerminalIndex), .. TerminalSignature.TypeParameters]
        : [];

    public bool IteratesSpan => State?.Walk(Plan.Terminal.Kind) == WalkForm.Span;

    public bool ReadsByIndex => State?.Walk(Plan.Terminal.Kind) == WalkForm.Index;

    public CsType Root => Upstream is not null ? SteppedForm.Of(Element(0))
        : Plan.Root == RootKind.List ? Cs.Generic("global::System.Collections.Generic.List", Element(0))
        : Cs.Array(Element(0));

    public CsType Items => WalksWindow && Plan.Root == RootKind.List
        ? Cs.Generic("global::System.Collections.Generic.IList", Element(0))
        : Root;

    public CsType Carrier => IsGeneric ? Cs.Generic(ClassName, [.. CarrierArguments]) : Cs.Type(ClassName);

    public CsExpression CarrierQualifier => IsGeneric
        ? NodeFactory.GenericName(ClassName, CarrierArguments)
        : Cs.Id(ClassName);

    public CsExpression TakeSlot => PerSite ? CarrierQualifier.Member(SlotStripes.Take).Call() : Cs.Id(SlotName);

    public CsExpression PutSlot =>
        _siteSlot ?? (PerSite ? CarrierQualifier.Member(SlotStripes.Put).Call() : Cs.Id(SlotName));

    public CsExpression RootPutSlot => _siteSlot ?? RootLevel.PutSlot;

    public bool OwnFrame =>
        !PerSite && (TerminalForms.ThrowsFromItsLoop(Plan.Terminal.Kind) || FillsAWindow || FillsAWhole);

    public bool FillsAWindow =>
        Emission is TerminalEmission.MappedWindowToArray or TerminalEmission.MappedWindowToList;

    private bool FillsAWhole => Emission is TerminalEmission.FusedToArray or TerminalEmission.FusedToList
        && Cut == 0
        && !Wraps;

    public bool IsTheSitesOwn => OwnFrame || Arguments is not null;

    public IEnumerable<string> DistinctElementTexts =>
        Enumerable.Range(1, TerminalIndex).Select(ElementText).DistinctBy(TypeText.RunTimeType);

    public string Method(int stage) => OperatorName(stage) + stage;

    public string Local(int stage) => char.ToLowerInvariant(OperatorName(stage)[0]) + OperatorName(stage)[1..] + stage;

    public string Field(int stage) => "_" + Local(stage);

    public string TerminalMethod => Plan.Terminal.Kind.ToString() + TerminalIndex;

    public string Accumulator => char.ToLowerInvariant(Plan.Terminal.Kind.ToString()[0])
        + Plan.Terminal.Kind.ToString()[1..];

    public string SourceName(int stage) => IsSequence(stage) ? "first" : "source";

    public string ArgumentName(int stage) => Counted(stage) ? "count"
        : IsSequence(stage) ? "second"
        : !IsDelegate(stage) ? "element"
        : OperatorTraits.Filters(Plan.Stages[stage].Operator) ? "predicate"
        : "selector";

    private static bool Adds(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private static bool IsCount(Stage stage) => stage.ArgumentKind == ArgumentKind.Count;

    private UnitEdge? EdgeAt(int stage) => Plan.Stages.Take(stage)
        .Aggregate(Start, (state, link) => state.Next(link.Operator)!)
        .Edge(Plan.Stages[stage].Operator);

    private UnitState? Folded(IEnumerable<OperatorKind> operators) =>
        operators.Aggregate((UnitState?)Start, (state, op) => state?.Next(op));

    internal UnitState Start => Upstream is null
        ? UnitTable.Start(Plan.Root)
        : UnitTable.Of(UnitKind.ListOpaqueSequence);

    private IEnumerable<CsType> CarrierArguments =>
        Arguments?.Select(TypeText.Parse) ?? Parameters.Select(Cs.TypeParameter);

    private FormSignature TerminalSignature => FormSignatures.Of(TerminalForms.Argument(Plan.Terminal.Kind));

    private string OperatorName(int stage) => Plan.Stages[stage].Operator.ToString();

    private string SignatureDelegateText(int stage) => FormSignatures.Link(
        Plan.Stages[stage].Operator,
        SignatureText(stage),
        OperatorTraits.Filters(Plan.Stages[stage].Operator) ? "bool" : SignatureText(stage + 1));
}
