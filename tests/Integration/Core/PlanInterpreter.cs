using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// Runs a CorePlan as its renderer must: links check, the terminal checks, one loop runs, the sink answers.
internal sealed class PlanInterpreter(PlanLaws laws)
{
    public static readonly SourceKind[] Sources =
        [SourceKind.Array, SourceKind.List, SourceKind.Range, SourceKind.Repeat];

    public static readonly OperatorKind[] Stages = [OperatorKind.Where, OperatorKind.Select];

    public static readonly TerminalKind[] Sinks =
        [.. PlanSinkLaws<int>.All.Keys.Concat(PlanPosition.Kinds).Order()];

    // The terminal arguments System.Linq refuses when they are null.
    private static readonly HashSet<string> Refused =
        ["predicate", "selector", "func", "resultSelector", "keySelector", "elementSelector", "second"];

    public static bool MayBeNull(string argument) => argument == "comparer" || Refused.Contains(argument);

    public object? Run(CorePlan plan, PlanWorld world)
    {
        var segment = plan.Segments.Single();
        if (!Sources.Contains(segment.Source.Kind) || segment.Barrier is not null)
        {
            throw new NotSupportedException("No law for the segment " + segment);
        }

        var source = world.Source();
        var absent = new List<string>();
        var lambdas = Linked(segment, source, world, absent);
        var given = Given(plan.Sink, world, absent);
        var walked = laws.View(plan);
        if (PlanPosition.Kinds.Contains(plan.Sink.Kind))
        {
            return Positioned(plan, source!, world, lambdas, given);
        }

        var items = Staged(walked.Stages, lambdas, Read(walked.Source.Kind, source!, world.Situation.Size));
        return plan.Element switch
        {
            "int" => Ended<int>(plan, items, given, world),
            "string" => Ended<string>(plan, items, given, world),
            _ => Ended<long?>(plan, items, given, world),
        };
    }

    // An empty source is answered without a loop; a list counts itself, a generated root is never walked empty.
    private object? Positioned(
        CorePlan plan,
        IEnumerable<int> source,
        PlanWorld world,
        Dictionary<int, Delegate> lambdas,
        object?[] given)
    {
        var walked = laws.View(plan);
        var size = world.Situation.Size;
        var capabilities = laws.Capabilities(walked);
        var position = new PlanPosition(capabilities, size)
        {
            Walked = Read(walked.Source.Kind, source, size),
            Read = at => At(walked.Source.Kind, source, at),
            Staged = (leftOut, items) => Staged(
                walked.Stages.Where(node => capabilities.Elided.Contains(node.Link) == leftOut), lambdas, items),
        };
        object? nothing = plan.Element == "int" ? 0 : null;
        return position.Answer(plan.Sink.Kind, given.Length > 0 ? given[0] : null, nothing);
    }

    private static object? At(SourceKind view, IEnumerable<int> source, int at) => view switch
    {
        SourceKind.Range => at + 1,
        SourceKind.Repeat => 1,
        _ => ((IList<int>)source)[at],
    };

    private IEnumerable<object?> Staged(
        IEnumerable<StageNode> stages,
        Dictionary<int, Delegate> lambdas,
        IEnumerable<object?> items) =>
        stages.Aggregate(items, (before, node) => Between(Stage(node, lambdas, before)));

    // Each link checks its source and lambda before the next argument is evaluated.
    private Dictionary<int, Delegate> Linked(
        PlanSegment segment,
        IEnumerable<int>? source,
        PlanWorld world,
        List<string> absent)
    {
        var lambdas = new Dictionary<int, Delegate>();
        if (source is null)
        {
            absent.Add("source");
        }

        foreach (var node in segment.Stages)
        {
            if (world.Argument(node.Link) is { } lambda)
            {
                lambdas[node.Link] = lambda;
            }
            else
            {
                absent.Add(laws.ParamName(node));
            }

            if (laws.ChecksAtTheLink)
            {
                Rejected(absent);
            }

            world.Made(node.Link);
        }

        return lambdas;
    }

    // Every argument is evaluated before the terminal refuses the first null one in its order.
    private static object?[] Given(SinkNode sink, PlanWorld world, List<string> links)
    {
        object?[] given = [.. sink.Arguments.Select((argument, at) => world.Given(at, argument.Name))];
        world.Terminal();
        Rejected([.. links, .. sink.Arguments
            .Where((argument, at) => given[at] is null && Refused.Contains(argument.Name))
            .Select(argument => argument.Name)]);
        return given;
    }

    private static void Rejected(List<string> absent)
    {
        if (absent.Count > 0)
        {
            throw new ArgumentNullException(absent[0]);
        }
    }

    // An empty source is answered without a loop; only a list still walks a second sequence for SequenceEqual.
    private object? Ended<T>(CorePlan plan, IEnumerable<object?> items, object?[] given, PlanWorld world)
    {
        var size = world.Situation.Size;
        var walked = laws.View(plan);
        var unknown = new Capabilities(CountCost.Unknown, AccessKind.Forward, ElementOrder.Source);
        var list = plan.First.Source.Kind == SourceKind.List && !laws.TakesAnEmptyListForAnEmptyArray;
        var stream = new PlanStream<T>(items.Cast<T>(), given)
        {
            Length = size,
            Capabilities = size == 0 ? unknown : laws.Capabilities(walked),
            Laws = laws,
            Handed = size == 0 && !list,
        };
        return PlanSinkLaws<T>.All[plan.Sink.Kind](stream);
    }

    // An array is read as it stands, a list by its enumerator or by position up to the count taken first.
    private static IEnumerable<object?> Read(SourceKind view, IEnumerable<int> source, int size) => source switch
    {
        _ when view == SourceKind.Range => Counted(size, at => at + 1),
        _ when view == SourceKind.Repeat => Counted(size, _ => 1),
        List<int> list when view != SourceKind.List => Counted(list.Count, at => list[at]),
        _ => Walked(source),
    };

    private static IEnumerable<object?> Walked(IEnumerable<int> source)
    {
        foreach (var item in source)
        {
            yield return item;
        }
    }

    private static IEnumerable<object?> Counted(int size, Func<int, int> read)
    {
        for (var at = 0; at < size; at++)
        {
            yield return read(at);
        }
    }

    private static IEnumerable<object?> Stage(
        StageNode node,
        Dictionary<int, Delegate> lambdas,
        IEnumerable<object?> items)
    {
        if (!Stages.Contains(node.Operator))
        {
            throw new NotSupportedException("No law for the stage " + node.Operator);
        }

        foreach (var item in items)
        {
            var applied = Applied(lambdas[node.Link], item);
            if (node.Operator == OperatorKind.Select)
            {
                yield return applied;
            }
            else if ((bool)applied!)
            {
                yield return item;
            }
        }
    }

    private static object? Applied(Delegate lambda, object? item) => lambda switch
    {
        Func<int, bool> test => test((int)item!),
        Func<string, bool> test => test((string)item!),
        Func<long?, bool> test => test((long?)item),
        Func<int, string> map => map((int)item!),
        Func<string, int> map => map((string)item!),
        Func<int, int> map => map((int)item!),
        Func<int, long?> map => map((int)item!),
        Func<long?, long?> map => map((long?)item),
        _ => throw new NotSupportedException("No way to apply " + lambda.GetType()),
    };

    private IEnumerable<object?> Between(IEnumerable<object?> items) =>
        laws.ElementByElement ? items : items.ToList();
}
