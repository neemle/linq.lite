using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A chain as its carrier holds it: counts within 48 bytes, folded for a stepped walk, unnamed types as object.
internal sealed class ChainShape
{
    public const string CarrierName = "Carrier";
    public const string SlotName = "slot";
    public const string SiteTag = "TSite";
    public const string SourceFieldName = "_source";
    public const string ItemsName = "items";

    private static readonly HashSet<TerminalEmission> Parted =
    [
        TerminalEmission.WrappedAny,
        TerminalEmission.WrappedFirst,
        TerminalEmission.WrappedFirstOrDefault,
        TerminalEmission.WrappedLast,
        TerminalEmission.WrappedLastOrDefault,
        TerminalEmission.WrappedElementAt,
        TerminalEmission.WrappedElementAtOrDefault,
        TerminalEmission.WrappedContains,
    ];

    private static readonly HashSet<TerminalKind> AlwaysShown =
    [
        TerminalKind.Contains,
        TerminalKind.ContainsComparer,
        TerminalKind.LastPredicate,
        TerminalKind.LastOrDefaultPredicate,
    ];

    private static readonly HashSet<TerminalKind> ShownOverAList =
    [
        TerminalKind.Single,
        TerminalKind.SingleOrDefault,
        TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

    private PlanFold _fold;

    private CsExpression? _siteSlot;
    private SizeOptForm? _form;
    private SizeOptMode? _sizeOptimised;
    private ChainShape? _decides;
    private bool _deciding;
    private bool? _asWritten;
    private IReadOnlyCollection<int> _open = [];
    private IReadOnlyCollection<int>? _kept;

    private ChainShape? _terminal;

    private bool? _walksSpan;

    private bool _shares;

    private bool _partMayBeEmpty;

    private IReadOnlyCollection<int>? _places;

    private int[] _dropped = [];

    private bool _counted;
    private int[]? _named;
    private bool _keepsRoot;
    private bool _oneSite;
    private string? _listed;

    private HashSet<int>? _uppersRead;

    private IReadOnlyList<string>? _signatures;

    private IReadOnlyList<string>? _implemented;

    private IReadOnlyList<string>? _positions;

    public ChainShape(ChainPlan plan, PlanFold fold, ChainShape? upstream = null)
    {
        Plan = plan;
        _fold = fold;
        Upstream = upstream;
        Groups = fold.Groups;
        State = fold.State;
        DeadSkips = fold.DeadSkips;
        Opened = Wraps && (upstream is not null || (plan.TypeParameters.Length > 0 && plan.Stages.Length > 1)
            || fold.HoldsASequence);
        Uniform = fold.Uniform;
    }

    public bool Uniform { get; }

    internal ForeignTwin? Twin { get; set; }

    public bool RefusesEmptyArray => !_partMayBeEmpty && EmptyArray.OverArray(this);

    public bool IsStaged { get; private set; }

    internal ChainShape StagedAs(UnitState state)
    {
        var copy = Copy();
        copy.IsStaged = true;
        copy.State = state;
        copy.Groups = [];
        copy.DeadSkips = SkipTree.None;
        return copy;
    }

    public ChainPlan Plan { get; private set; }

    public ChainShape? Upstream { get; }

    public bool Pulled { get; init; }

    public bool WalksInItsTerminal { get; private set; }

    internal ChainShape InItsTerminal()
    {
        var copy = Copy();
        copy.WalksInItsTerminal = true;
        return copy;
    }

    public UnitState? State { get; private set; }

    public SizeOptTree? Choices { get; private set; }

    public bool Compact => _form is not null;

    internal bool MapsAfterTheDispose => _form is { Built.SelectsOverAFilter: true } && WalksCollection
        && Plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault;

    public SizeOptMode SizeOptimised
    {
        get
        {
            if (_sizeOptimised is null)
            {
                _deciding = true;
                _sizeOptimised = _decides?.SizeOptimised ?? SizeOptMode.Of(this);
                _deciding = false;
            }

            return _sizeOptimised;
        }
    }

    private UnitAnswer? Answer => _form is { } form ? form.Answer(Plan.Root, Plan.Terminal.Kind)
        : Opened && State is { IsWrapper: true } && !TerminalForms.Reduces(Plan.Terminal.Kind)
            ? EmissionWalks.Opened(State, Plan.Terminal.Kind)
        : State?.Cell(Plan.Terminal.Kind);

    public TerminalEmission? Emission => Answer?.Emission;

    public WalkForm? Walk => _listed is null ? Answer?.Walk ?? State?.Walk(Plan.Terminal.Kind) : WalkForm.Enumerator;

    public string ListName => _listed ?? ItemsName;

    public bool MayEnumerateFromEnd =>
        Upstream is null && Plan.Root == RootKind.List && TerminalForms.CountsFromEnd(Plan.Terminal);

    public bool KeepsRoot => _keepsRoot || (Emission is { } emission && Parted.Contains(emission))
        || SkippedWrapper.Asks(this);

    public bool CheapLength => Emission == TerminalEmission.AnyCheapLength;

    public bool IsWindow => _form?.Built.IsWindow
        ?? State?.Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;

    public bool IsSelectWindow => _form is { } form
        ? form.Built is { Kind: SizeOptKind.IListSkipTakeSelect, IsWindow: true }
        : State?.Kind == UnitKind.IListSkipTakeSelect;

    public bool WalksWindow => _form?.Built.OverWindow ?? State?.Window is not null;

    public bool IsSkipTake => _form is { } form
        ? form.Built.Kind == SizeOptKind.IEnumerableSkipTake
        : State?.Kind == UnitKind.IEnumerableSkipTake;

    public bool IsIteratorSelect => !Compact && State?.Kind == UnitKind.IteratorSelect;

    public bool SkipsAWrapper => !Compact && State is { SkipsAWrapper: true };

    internal bool Dropped(int stage) => _dropped.Contains(stage);

    internal bool DropsLinks => _dropped.Length > 0;

    internal int LastKept => BehindPartition && !_counted
        ? -1
        : Enumerable.Range(0, Plan.Stages.Length).LastOrDefault(stage => !Dropped(stage), -1);

    internal ChainShape Unskipped(IEnumerable<int> links)
    {
        var copy = Without(links);
        copy._keepsRoot = KeepsRoot;
        return copy;
    }

    internal IReadOnlyList<PartitionGroup> Groups { get; private set; }

    internal PartitionGroup? WindowGroup => Groups.FirstOrDefault(group => group.Window);

    internal IEnumerable<PartitionGroup> SkipTakeGroups => Groups.Where(group => !group.Window);

    internal SkipTree? DeadSkips { get; private set; }

    internal IReadOnlyDictionary<int, RangeForm> Forms { get; private set; } = new Dictionary<int, RangeForm>();

    public IReadOnlyList<int> RangeLinks => [.. Enumerable.Range(0, Plan.Stages.Length).Where(IsRange)];

    public bool Ranged => Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Range);

    public bool AsWritten => _asWritten ??= Compact || Ranged || (OverGenerated && !Stepped)
        || SkipTakeTerminal.MayNest(this) || (HasCounts && CountsApart) || CountsAreSmaller;

    private bool CountsAreSmaller => !Stepped && Upstream is null && Plan.Stages.Length == 4
        && Plan.Stages.Count(stage => stage.Operator is OperatorKind.Where or OperatorKind.Select) == 2
        && Plan.Stages.Count(PartitionGroup.Partitions) == 2
        && PartitionGroup.Of(Plan).Any(group => !group.Window);

    private bool CountsApart => Plan.Collection is not null
        || (!Stepped && (AsksParts || SizeOptimised.Terminal is not null));

    private ChainShape Copy()
    {
        if (!_deciding)
        {
            _ = AsWritten;
        }

        return (ChainShape)MemberwiseClone();
    }

    private ChainShape Part()
    {
        var copy = Copy();
        copy._partMayBeEmpty = Wraps || !RefusesEmptyArray;
        return copy;
    }

    internal IReadOnlyList<ChainShape> Plans => Uniform ? [this] : RangeLinks.Aggregate(
        (IReadOnlyList<ChainShape>)[this],
        (plans, link) => [.. plans.SelectMany(plan => plan.At(link))]);

    internal int? Fed => Enumerable.Range(0, Stages).Where(link => Form(link) == RangeForm.KeepsLast)
        .Select(link => (int?)link).LastOrDefault();

    internal IReadOnlyList<int> Rings =>
        [.. Enumerable.Range(0, Stages).Where(link => link > (Fed ?? -1) && Form(link) == RangeForm.HoldsBack)];

    internal RangeForm Form(int link) => Forms.GetValueOrDefault(link);

    internal bool CountedAt(int link) => StateAt(link) is { CheaplyCounted: true };

    internal ChainShape With(int link, RangeForm form)
    {
        var copy = Copy();
        copy.Forms = new Dictionary<int, RangeForm>(Forms) { [link] = form };
        copy.Groups = PartitionGroup.Of(Plan, copy.Forms, Upstream is not null);
        copy.State = copy.Folded();
        copy.DeadSkips = copy.Tree();
        return copy;
    }

    internal ChainShape Before(int fed)
    {
        var copy = Part();
        copy.StageCount = fed;
        copy.Groups = [.. Groups.Where(group => group.Position < fed)];
        copy.State = UnitTable.RangedOver(StateAt(fed)!);
        return copy;
    }

    internal ChainShape After(int fed)
    {
        var copy = Copy();
        copy.Groups = [.. Groups.Where(group => group.Position > fed)];
        return copy;
    }

    private IEnumerable<ChainShape> At(int link) => CountedAt(link)
        ? [this, With(link, RangeForm.Counted)]
        : [this, With(link, RangeForm.KeepsLast), With(link, RangeForm.HoldsBack)];

    internal UnitState? StateAt(int link) => Forms.Count == 0 && _dropped.Length == 0
        ? _fold.StateAt(link)
        : UnitTable.Follow(Start, Enumerable.Range(0, link).Except(_dropped).Select(StepOf));

    private SkipTree? Tree() => SkipTree.Of(Start, [.. Enumerable.Range(0, Plan.Stages.Length).Select(StepOf)]);

    internal HashSet<int> UppersRead => _uppersRead ??= CountState.UppersRead(this);

    public ChainShape Under(SizeOptTree tree, IReadOnlyCollection<int> open, IReadOnlyCollection<int> kept)
    {
        var copy = In(tree.Forms.First());
        copy.Choices = tree;
        copy._open = open;
        copy._kept = kept;
        return copy;
    }

    public bool Keeps(int stage) => (_kept ?? SizeOptimised.Kept).Contains(stage);

    public bool Moves(int stage) => _form is { } form && Keeps(stage) && !form.Idle.Contains(stage)
        && !form.Groups.Any(group => group.Links.Contains(stage));

    public bool Tests(int stage) => _open.Contains(stage);

    public ChainShape In(SizeOptForm form)
    {
        var copy = Copy();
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

        var copy = Copy();
        copy.Groups =
        [
            .. Groups.Select(group => group with { Links = [.. group.Links.Except(stages)] })
                .Where(group => group.Links.Count > 0),
        ];
        copy._dropped = [.. _dropped, .. stages];
        copy.State = copy.Folded();
        return copy;
    }

    internal ChainShape Excluding(int link)
    {
        var copy = Part();
        var kept = Enumerable.Range(0, Plan.Stages.Length).Where(stage => stage != link).ToList();
        copy.Plan = Plan with { Stages = [.. kept.Select(stage => Plan.Stages[stage])] };
        copy._named = [.. kept.Select(Named)];
        copy.StageCount = -1;
        copy._signatures = _signatures is null ? null : [.. _signatures.Where((_, place) => place != link + 1)];
        copy.DecidesBy(null);
        copy._asWritten = AsWritten ? true : null;
        copy._open = [.. Enumerable.Range(0, kept.Count).Where(at => PartitionGroup.Partitions(copy.Plan.Stages[at]))];
        copy._fold = new PlanFold(copy.Plan, Upstream is not null);
        copy.Groups = copy._fold.Groups;
        copy.State = copy.Folded();
        copy.DeadSkips = copy.Tree();
        return copy;
    }

    private int Named(int stage) => _named is null ? stage : _named[stage];

    public ChainShape NamedAtTheTerminal(ChainPlan plan, IReadOnlyList<string> arguments)
    {
        var named = new List<ChainShape>();
        foreach (var carrier in Objects)
        {
            var copy = carrier.Copy();
            copy.Plan = plan;
            copy.Arguments = [.. arguments.Take(carrier.Parameters.Count)];
            copy.Carriers = named;
            copy.DecidesBy(null);
            named.Add(copy);
        }

        var shape = Copy();
        shape._terminal = named[^1];
        foreach (var other in Objects.Append(shape))
        {
            other.DecidesBy(named[^1]);
        }

        return shape;
    }

    private void DecidesBy(ChainShape? terminal)
    {
        _decides = terminal;
        _sizeOptimised = null;
        _asWritten = null;
    }

    public ChainShape ForLinks()
    {
        if (_positions is null)
        {
            return this;
        }

        var copy = Copy();
        copy._signatures = _positions;
        return copy;
    }

    public ChainShape LinkedBy(IReadOnlyList<string> positions)
    {
        _positions = positions;
        return this;
    }

    public ChainShape Before(int end, TerminalKind terminal, params TerminalArgument[] arguments)
    {
        var copy = Part();
        var result = TerminalForms.ResultType(terminal, ElementText(end));
        copy.Plan = Plan with
        {
            Stages = [.. Plan.Stages.Take(end)],
            Terminal = Plan.Terminal.Kind == terminal && arguments.Length == 0
                ? Plan.Terminal
                : Plan.Terminal with { Kind = terminal, ResultType = result, Arguments = [.. arguments] },
        };
        copy._fold = new PlanFold(copy.Plan, Upstream is not null);
        copy._keepsRoot = KeepsRoot;
        copy.StageCount = -1;
        copy.State = copy.Folded();
        copy.DeadSkips = copy.Tree();
        return copy;
    }

    internal ChainShape Sharing(UnitState state, bool cuts, IReadOnlyCollection<int>? places)
    {
        var copy = Copy();
        copy._shares = true;
        copy._places = places;
        copy.State = state;
        copy.Groups = cuts ? [.. Groups.Where(group => !group.Window || state.Window is not null)] : [];
        return copy;
    }

    internal IReadOnlyList<SkipPlace> Places(PartitionGroup group) =>
        _shares ? SkipPlace.Of(Plan, group) : [new SkipPlace(group.Position, [], true)];

    public ChainShape Source()
    {
        var source = (!_shares
            ? Without(Groups[^1].Links).Walked()
            : Sharing(IsIteratorSelect ? State!.Source!.Source! : State!.Source!, true, null).Behind(Groups[^1]))
            .Asked();
        source._walksSpan = WalksSpan;
        return source;
    }

    internal bool BehindPartition { get; private set; }

    internal string? ScanTarget { get; private set; }

    internal ChainShape Counted()
    {
        var copy = Copy();
        copy._counted = true;
        return copy;
    }

    internal ChainShape Aimed(string target)
    {
        var copy = Copy();
        copy.ScanTarget = target;
        return copy;
    }

    private ChainShape Asked()
    {
        BehindPartition = true;
        return this;
    }

    private ChainShape Walked()
    {
        State ??= StateAt(Plan.Stages.Length);
        return this;
    }

    private ChainShape Behind(PartitionGroup last)
    {
        Groups = [.. Groups.Where(group => group != last)];
        return this;
    }

    public ChainShape? Relisted
    {
        get
        {
            if (Compact || Plan is not { Root: RootKind.Collection, Collection.IsExact: false } || Wraps
                || CountedTerminal.Answered(Plan))
            {
                return null;
            }

            var copy = Rooted(Plan with { Root = RootKind.Listed });
            return copy.State!.Walk(Plan.Terminal.Kind) == WalkForm.Enumerator ? null : copy;
        }
    }

    public bool SortsAtRunTime => Upstream is null && RunTimeRoot.Sorts(Plan);

    public ChainShape Sorted(RootKind root)
    {
        var copy = Rooted(Plan with { Root = root, Collection = null });
        copy._sizeOptimised = SizeOptimised;
        return copy;
    }

    private ChainShape Rooted(ChainPlan plan)
    {
        var copy = Copy();
        copy.Plan = plan;
        copy._fold = new PlanFold(plan, Upstream is not null);
        copy.Groups = copy._fold.Groups;
        copy.State = copy.Folded();
        copy.DeadSkips = copy.Tree();
        return copy;
    }

    public bool WalksItsRoot => Upstream is null && Plan.Root != RootKind.Collection;

    public bool SizedByCells => Upstream is null && Plan.Opening is { Method: "Cast" }
        && Plan.Stages.All(stage => stage.Operator == OperatorKind.Select);

    public bool WalksCollection => Upstream is null
        && Plan.Root is RootKind.Collection or RootKind.Listed && !WalksWindow && !ReadsByIndex;

    public bool WalksSpan => _walksSpan ?? (IteratesSpan && !WalksWindow);

    public CsType WalkedType => WalksSpan ? ListBuilderNames.SpanOf(Element(0)) : Items;

    public CsType ListType => _listed is null ? WalkedType : Root;

    public CsType CursorType => OverGenerated
        ? new CsType(RootItems.Walk) { Form = TypeForm.Nested, Element = ListType }
        : NodeFactory.Enumerator(ListType);

    internal PartitionGroup GroupOf(int stage) => Groups.First(group => group.Links.Contains(stage));

    public bool HasCounts => Plan.Stages.Any(PartitionGroup.Partitions) || Upstream is { HasCounts: true };

    public bool Counted(int stage) => PartitionGroup.Partitions(Plan.Stages[stage]);

    public bool IsRange(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Range;

    public bool Cuts(int stage, OperatorKind count) => OperatorTraits.Cuts(Plan.Stages[stage].Operator, count);

    public bool IsDelegate(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Delegate;

    public bool HasArgument(int stage) => Plan.Stages[stage].ArgumentKind != ArgumentKind.None;

    public bool IsChecked(int stage) => Plan.Stages[stage].ArgumentKind
        is ArgumentKind.Delegate or ArgumentKind.Sequence or ArgumentKind.Operand;

    public bool IsReference(int stage) => IsChecked(stage) || Plan.Stages[stage].ArgumentKind == ArgumentKind.Comparer;

    public bool IsSequence(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Sequence;

    public bool OnlyMaps => Upstream is null && Plan.Stages.All(stage =>
        OperatorTraits.Maps(stage.Operator) && !OperatorTraits.Indexed(stage.Operator));

    public bool IsItem(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Item;

    public bool IsSize(int stage) => Plan.Stages[stage].ArgumentKind == ArgumentKind.Size;

    public bool IsGeneratedOperand(int stage) => Plan.Stages[stage].OperandRoot is { } operand
        && RootTraits.Generated(operand);

    public bool HasGeneratedOperands => Enumerable.Range(0, Plan.Stages.Length).Any(IsGeneratedOperand);

    public CsType HeldType(int stage) => IsGeneratedOperand(stage)
        ? RootItems.Type(Plan.Stages[stage].OperandRoot!.Value, ElementText(stage), IsGeneric)
        : Delegate(stage);

    public int FirstWrapper => Array.FindIndex(
        Plan.Stages.ToArray(),
        stage => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence);

    public bool Wraps => FirstWrapper >= 0;

    public bool Opened { get; }

    public bool AsksParts => Wraps && !Opened && !Segmented;

    public bool Segmented => Upstream is null && Plan.Root is RootKind.Collection or RootKind.Listed
        && Plan.Stages.Any(stage => OperatorTraits.Joins(stage.Operator));

    public bool ShowsParts => RunsLambdas || TerminalForms.Builds(Plan.Terminal.Kind)
        || AlwaysShown.Contains(Plan.Terminal.Kind)
        || (Plan.Root == RootKind.List && ShownOverAList.Contains(Plan.Terminal.Kind));

    public bool RunsLambdas => Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Delegate);

    public bool WrapsTheRoot => Plan.Stages.Take(1).Any(Adds);

    public bool LeavesAtTheLink => Opened
        ? WrapsTheRoot && (Plan.Root == RootKind.List || IsSequence(0))
        : Wraps && (Plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Sequence)
            || (Plan.Root == RootKind.List && FirstWrapper == 0)
            || LeavesIndexedLists
            || EmptyArray.Applies(this));

    public bool TakesReturned => LeavesIndexedLists || Opened || SortsAtRunTime || DefaultsAnEmptied
        || RightJoinForm.OutlivesAnEmptyArray(this)
        || Upstream is { TakesReturned: true }
        || Plan.Stages.Take(1).Any(stage => stage.Origin == OperatorKind.SkipLast);

    public bool LeavesIndexedLists => Upstream?.LeavesIndexedLists ?? (Plan.ThroughSequence
        || (Plan.Root == RootKind.List && (Plan.Stages.Length == 0
            ? Plan.Terminal.Viewed
            : LeftByTheFirst(Plan.Stages[0]))));

    private static bool LeftByTheFirst(Stage stage) =>
        (stage.Viewed && !OperatorTraits.Joins(stage.Operator))
        || OperatorTraits.Indexed(stage.Operator) || OperatorTraits.Later(stage.Operator);

    public bool OverGenerated => RootTraits.Generated(Plan.Root);

    public bool Enters(int stage) => stage == 0 && !OverGenerated;

    public bool Narrows(int stage) => RootTraits.Narrows(Plan, stage);

    public bool MayCollapse(int stage) => EdgeAt(stage) is { MayCollapse: true };

    internal bool DefaultsAnEmptied => Enumerable.Range(1, Math.Max(Plan.Stages.Length - 1, 0)).Any(link =>
        Plan.Stages[link].Operator is OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue
        && Enumerable.Range(0, link).Any(MayCollapse));

    public int Cut => _form?.Cut ?? (IsStaged || Plan.Terminal.Viewed ? Stages
        : Math.Max(Math.Max(Forms.Keys.DefaultIfEmpty(-1).Max(), LastBar) + 1, LastView));

    private int LastView => Array.FindLastIndex(Plan.Stages.ToArray(), stage => stage.Viewed);

    public CsType ReadElement => Plan.Terminal is { Viewed: true, SourceElement: { } read }
        ? TypeText.Parse(read)
        : Element(TerminalIndex);

    public IReadOnlyList<int> Undecided => _form?.Undecided ?? [];

    public int TrailingCut => _places is null ? CutFrom(Groups[^1].Position) : TrailingCuts[0];

    public bool MovesTheCut => _places is not null && TrailingCuts.Count > 1;

    public IReadOnlyList<int> TrailingCuts => _places is null
        ? [TrailingCut]
        : [.. _places.Where(place => place > LastBar).Select(CutFrom).Distinct().Order()];

    private int LastBar => Array.FindLastIndex(
        Plan.Stages.ToArray(), stage => OperatorTraits.Bars(stage.Operator));

    private int CutFrom(int place) => Enumerable.Range(place, Stages - place)
        .Where(stage => OperatorTraits.Maps(Plan.Stages[stage].Operator))
        .DefaultIfEmpty(Stages)
        .First();

    public string LengthMember => Plan.Root == RootKind.Collection ? Plan.Collection!.Length
        : Plan.Root == RootKind.Array || OverGenerated || IteratesSpan ? "Length"
        : "Count";

    public bool Holds(int stage) => HasArgument(stage) && (!Narrows(stage) || Keeps(stage))
        && (!IsItem(stage) || Opened
            || Plan.Terminal.Kind != TerminalKind.Count
            || Plan.Stages.Skip(stage).Any(later => later.ArgumentKind == ArgumentKind.Delegate));

    public IEnumerable<int> LoadedStages =>
        Enumerable.Range(0, Stages).Where(stage => (!Narrows(stage) || (Compact && Keeps(stage)))
            && (Compact || IsSequence(stage)
                || (Counted(stage) ? AsWritten : Ranged || (!CheapLength && Holds(stage)))));

    public string ClassName { get; init; } = CarrierName;

    public IReadOnlyList<string> Parameters { get; init; } = [];

    public IReadOnlyList<string>? Arguments { get; private set; }

    public ChainShape AtTheTerminal => _terminal ?? this;

    public bool NamesItsCarrier => Arguments is not null || _terminal is not null;

    public IReadOnlyList<string>? Implemented
    {
        get => _implemented;
        init => _implemented = value;
    }

    public IReadOnlyList<string>? Signatures
    {
        get => _signatures;
        init => _signatures = value;
    }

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

    public int HolderLevel(int stage)
    {
        var (low, high) = (0, Carriers.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = Carriers[middle].FirstStage <= Named(stage) ? (middle, high) : (low, middle - 1);
        }

        return low + 1;
    }

    public ChainShape ObjectOf(int stage) => Prefix is { } prefix && stage < prefix.Stages
        ? prefix.ObjectOf(stage)
        : Objects[HolderLevel(stage) - 1];

    public int StageCount { get; internal set; } = -1;

    public int Stages => StageCount < 0 ? Plan.Stages.Length : StageCount;

    public int TerminalIndex => Plan.Stages.Length;

    public bool IsGeneric => Parameters.Count > 0;

    public IEnumerable<string> ImplementedTexts => Implemented ?? DistinctElementTexts;

    public ChainShape AtSite(CsExpression slot)
    {
        var shape = Copy();
        shape._siteSlot = slot;
        return shape;
    }

    public bool HandsBackMissing { get; private set; }

    public ChainShape HandingBackMissing()
    {
        var shape = Copy();
        shape.HandsBackMissing = true;
        return shape;
    }

    public ChainShape AtOneSite()
    {
        var shape = Copy();
        shape._oneSite = true;
        return shape;
    }

    public string ElementText(int position) =>
        position == 0 ? Plan.ElementType : Plan.Stages[position - 1].ResultElementType;

    public string SignatureText(int position) => Signatures?[position] ?? ElementText(position);

    public CsType Element(int position) => TypeText.Parse(ElementText(position));

    public CsType Sequence(int position) => Cs.Generic("IEnumerable", Element(position));

    public IEnumerable<TerminalArgument> CheckedArguments => TerminalForms.Applied(Plan.Terminal)
        .Zip(TerminalSignature.Arguments, (argument, row) => (argument, row.Checked))
        .Where(pair => pair.Checked)
        .Select(pair => pair.argument);

    public CsType TerminalSequence => Signature.SourceElement is { } source
        ? Cs.Generic("IEnumerable", TypeText.Parse(source))
        : Sequence(TerminalIndex);

    public CsType SignatureSequence(int position) =>
        Cs.Generic("IEnumerable", TypeText.Parse(SignatureText(position)));

    public CsType Yield(int stage) => OperatorTraits.Orders(Plan.Stages[stage].Operator)
        ? OrderedSequence(SignatureText(stage + 1))
        : SignatureSequence(stage + 1);

    public CsType Taken(int stage) => OperatorTraits.Refines(Plan.Stages[stage].Operator)
        ? OrderedSequence(ConsumedText(stage))
        : OperatorTraits.Converts(Plan.Stages[stage].Operator) ? Cs.Type("global::System.Collections.IEnumerable")
        : Plan.Stages[stage].OverArray ? TypeSpelling.ArrayOf(TypeText.Parse(ConsumedText(stage)))
        : ConsumedSequence(stage);

    public IEnumerable<string> OrderedTexts => Enumerable.Range(FirstStage, Stages - FirstStage)
        .Where(stage => OperatorTraits.Orders(Plan.Stages[stage].Operator))
        .Select(stage => ElementText(stage + 1))
        .DistinctBy(TypeText.RunTimeType);

    public static CsType OrderedSequence(string element) =>
        Cs.Generic("global::System.Linq.IOrderedEnumerable", TypeText.Parse(element));

    public CsType Delegate(int stage) => TypeText.Parse(Plan.Stages[stage].ArgumentType);

    public CsType SignatureDelegate(int stage) =>
        Signatures is null || Counted(stage) ? Delegate(stage)
        : IsDelegate(stage) ? TypeText.Parse(SignatureDelegateText(stage))
        : TypeText.Parse(SignatureText(stage));

    public CsType SignatureArgument(int stage) =>
        IsSequence(stage) ? ConsumedSequence(stage) : SignatureDelegate(stage);

    public string ConsumedText(int stage) => Plan.Stages[stage].Consumed ?? SignatureText(stage);

    public CsType ConsumedSequence(int stage) => Cs.Generic("IEnumerable", TypeText.Parse(ConsumedText(stage)));

    public bool NeedsCast(int stage) =>
        Signatures is not null && !Counted(stage) && ElementText(stage + 1) != SignatureText(stage + 1);

    public IEnumerable<string> StageParameters(int stage) =>
        IsGeneric ? new[] { SignatureText(stage), SignatureText(stage + 1) }.Distinct()
        : !Names(ElementText(stage + 1)) ? []
        : HasAnUnreadKey(stage) ? [Plan.Unwritten!, "TKey"]
        : [Plan.Unwritten!];

    public bool HasAnUnreadKey(int stage) => Names(ElementText(stage + 1))
        && OperatorTraits.Orders(Plan.Stages[stage].Operator);

    public IEnumerable<string> TerminalParameters => Plan.Unwritten is { } unwritten ? [unwritten]
        : IsGeneric && !TerminalForms.OverNumber(Plan.Terminal.Kind)
            ? [SignatureText(TerminalIndex), .. TerminalSignature.TypeParameters]
            : [];

    public bool Names(string text) =>
        Plan.Unwritten is { } unwritten && text.Contains(unwritten, StringComparison.Ordinal);

    public ChainShape Held()
    {
        if (Plan.Unwritten is not { } unwritten)
        {
            return this;
        }

        _ = SizeOptimised;
        var copy = Copy();
        copy.Plan = Erasure.Of(Plan, unwritten);
        copy._implemented = _implemented?.Select(text => Erasure.Erased(text, unwritten))
            .DistinctBy(TypeText.RunTimeType).ToList();
        return copy;
    }

    public ChainShape ByTheList(string name)
    {
        var copy = Copy();
        copy._listed = name;
        return copy;
    }

    public bool IteratesSpan => Walk == WalkForm.Span;

    public bool ReadsByIndex => Walk == WalkForm.Index;

    public CsType Root => Upstream is not null ? SteppedForm.Of(Element(0))
        : OverGenerated ? RootItems.Type(Plan)
        : Stored;

    private CsType Stored => Plan.Root switch
    {
        RootKind.Array => TypeSpelling.ArrayOf(Element(0)),
        RootKind.List => Cs.Generic("global::System.Collections.Generic.List", Element(0)),
        RootKind.Listed => Indexed,
        _ => Plan.Collection!.Type(ElementText(0)),
    };

    public CsType Items => WalksWindow && Plan.Root == RootKind.List && !Compact ? Indexed : Root;

    private CsType Indexed => Cs.Generic("global::System.Collections.Generic.IList", Element(0));

    public CsExpression FromSource(CsExpression source) => Plan.Root is RootKind.Array or RootKind.List
        ? NodeFactory.Cast(Root, source)
        : NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", Root).Call(source);

    public CsType Carrier => IsGeneric ? Cs.Generic(ClassName, [.. CarrierArguments]) : Cs.Type(ClassName);

    public CsExpression CarrierQualifier => IsGeneric
        ? NodeFactory.GenericName(ClassName, CarrierArguments)
        : Cs.Id(ClassName);

    public CsExpression TakeSlot => PerSite ? CarrierQualifier.Member(SlotStripes.Take).Call() : Cs.Id(SlotName);

    public CsExpression PutSlot =>
        _siteSlot ?? (PerSite ? CarrierQualifier.Member(SlotStripes.Put).Call() : Cs.Id(SlotName));

    public CsExpression RootPutSlot => _siteSlot ?? RootLevel.PutSlot;

    public bool OwnFrame => !PerSite && !Compact
        && (TerminalForms.ThrowsFromItsLoop(Plan.Terminal.Kind) || FillsAWindow || FillsAWhole || HoldsTheBody);

    public bool InlinesItsWalk => !Compact
        && (Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstPredicate || BareOverGenericRoot);

    public bool BareOverGenericRoot => IsGeneric && OverGenerated && Stages == 0;

    private bool HoldsTheBody => _oneSite && !LeavesAtTheLink && LoadedStages.Any(IsDelegate);

    public bool FillsAWindow =>
        Emission is TerminalEmission.MappedWindowToArray or TerminalEmission.MappedWindowToList;

    private bool FillsAWhole => Emission is TerminalEmission.FusedToArray or TerminalEmission.FusedToList
        && Cut == 0
        && !Wraps
        && !LeavesIndexedLists;

    public IEnumerable<string> DistinctElementTexts => Enumerable.Range(1, TerminalIndex).Select(ElementText)
        .Concat(OverGenerated ? [Plan.ElementType] : [])
        .DistinctBy(TypeText.RunTimeType);

    public string Method(int stage) => OperatorName(stage) + stage + Plan.Marker;

    public string Local(int stage) =>
        char.ToLowerInvariant(OperatorName(stage)[0]) + OperatorName(stage)[1..] + Named(stage);

    public string Field(int stage) => "_" + Local(stage);

    public string TerminalMethod => Plan.Terminal.Kind.ToString() + TerminalIndex + Suffix;

    public string Suffix => Plan.Marker + (Compact ? nameof(Compact) : string.Empty);

    public string Accumulator => char.ToLowerInvariant(Plan.Terminal.Kind.ToString()[0])
        + Plan.Terminal.Kind.ToString()[1..];

    public string SourceName(int stage) => Plan.Stages[stage].SourceName ?? (IsSequence(stage) ? "first" : "source");

    public string ArgumentName(int stage) => Plan.Stages[stage].ParamName is { } named ? named
        : IsRange(stage) ? "range"
        : Counted(stage) ? "count"
        : IsSequence(stage) ? "second"
        : !IsDelegate(stage) ? "element"
        : OperatorTraits.Filters(Plan.Stages[stage].Operator) ? "predicate"
        : "selector";

    public IEnumerable<string> ArgumentNames(int stage) => (HasArgument(stage) ? new[] { ArgumentName(stage) } : [])
        .Concat(Plan.Stages[stage].Rest.Select(argument => argument.ParamName));

    public IEnumerable<string> CheckedRest(int stage) => Plan.Stages[stage].Rest
        .Where(argument => argument.Kind is ArgumentKind.Delegate or ArgumentKind.Operand)
        .Select(argument => argument.ParamName);

    public string RestField(int stage, int at) => Field(stage) + "_" + at;

    public string RestLocal(int stage, int at) => Local(stage) + "_" + at;

    private static bool Adds(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private UnitEdge? EdgeAt(int stage) => StateAt(stage)!.Edge(StepOf(stage));

    internal UnitState? Followed(UnitState state, int link) => state.Edge(StepOf(link))?.Next;

    private LinkStep StepOf(int stage) =>
        LinkStep.Of(Plan.Stages[stage]) with { FromEnd = Form(stage) != RangeForm.FromStart };

    private UnitState? Folded() =>
        PlanFold.Read(StateAt(Plan.Stages.Length), Plan.Terminal);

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
