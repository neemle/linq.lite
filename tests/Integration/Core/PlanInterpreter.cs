using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// Runs a CorePlan as its renderer must: links check, an empty array is handed on, one loop runs, the sink answers.
internal sealed class PlanInterpreter(PlanLaws laws)
{
    public static readonly SourceKind[] Sources = [SourceKind.Array];

    public static readonly OperatorKind[] Stages = [OperatorKind.Where, OperatorKind.Select];

    public static readonly TerminalKind[] Sinks = [TerminalKind.Count, TerminalKind.ToArray];

    public object Run(CorePlan plan, PlanWorld world)
    {
        var segment = plan.Segments.Single();
        if (!Sources.Contains(segment.Source.Kind) || segment.Barrier is not null)
        {
            throw new NotSupportedException("No law for the segment " + segment);
        }

        var source = world.Source();
        var lambdas = Linked(segment, source, world);
        var element = Element(plan.Element);
        if (source!.Length == 0)
        {
            return Emptied(plan.Sink.Kind, element);
        }

        var items = segment.Stages.Aggregate(Read(source), (before, node) => Between(Stage(node, lambdas, before)));
        var capabilities = laws.Capabilities(segment);
        return plan.Sink.Kind switch
        {
            TerminalKind.Count => Counted(capabilities, source.Length, items),
            TerminalKind.ToArray when Sized(capabilities) => Filled(element, source.Length, items),
            TerminalKind.ToArray => Gathered(element, items),
            _ => throw new NotSupportedException("No law for the sink " + plan.Sink.Kind),
        };
    }

    // Each link checks its source and lambda before the next argument is evaluated.
    private Dictionary<int, Delegate> Linked(PlanSegment segment, int[]? source, PlanWorld world)
    {
        var lambdas = new Dictionary<int, Delegate>();
        var absent = new List<string>();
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

        world.Terminal();
        Rejected(absent);
        return lambdas;
    }

    private static void Rejected(List<string> absent)
    {
        if (absent.Count > 0)
        {
            throw new ArgumentNullException(absent[0]);
        }
    }

    private static IEnumerable<object> Read(int[] source)
    {
        foreach (var item in source)
        {
            yield return item;
        }
    }

    private static IEnumerable<object> Stage(
        StageNode node,
        Dictionary<int, Delegate> lambdas,
        IEnumerable<object> items)
    {
        foreach (var item in items)
        {
            switch (node.Operator)
            {
                case OperatorKind.Where:
                    if ((bool)Applied(lambdas[node.Link], item))
                    {
                        yield return item;
                    }

                    break;
                case OperatorKind.Select:
                    yield return Applied(lambdas[node.Link], item);
                    break;
                default:
                    throw new NotSupportedException("No law for the stage " + node.Operator);
            }
        }
    }

    private static object Applied(Delegate lambda, object item) => lambda switch
    {
        Func<int, bool> test => test((int)item),
        Func<string, bool> test => test((string)item),
        Func<int, string> map => map((int)item),
        Func<string, int> map => map((string)item),
        _ => throw new NotSupportedException("No way to apply " + lambda.GetType()),
    };

    private IEnumerable<object> Between(IEnumerable<object> items) =>
        laws.ElementByElement ? items : items.ToList();

    private static Type Element(string name) => name switch
    {
        "int" => typeof(int),
        "string" => typeof(string),
        _ => throw new NotSupportedException("No element type " + name),
    };

    private object Emptied(TerminalKind sink, Type element) => sink switch
    {
        TerminalKind.Count => 0,
        TerminalKind.ToArray => Empty(element),
        _ => throw new NotSupportedException("No empty answer for the sink " + sink),
    };

    private Array Empty(Type element)
    {
        if (!laws.SharesTheEmptyArray)
        {
            return Array.CreateInstance(element, 0);
        }

        return element == typeof(int) ? Array.Empty<int>() : Array.Empty<string>();
    }

    // A free count is the length; a walk runs the lambdas first; an unknown count is counted.
    private object Counted(Capabilities capabilities, int length, IEnumerable<object> items)
    {
        if (capabilities.Count == CountCost.Unknown)
        {
            return Walked(items);
        }

        if (capabilities.Count == CountCost.Walk && laws.WalksAKnownCount)
        {
            Walked(items);
        }

        return length;
    }

    private static int Walked(IEnumerable<object> items)
    {
        var count = 0;
        foreach (var _ in items)
        {
            count++;
        }

        return count;
    }

    private static bool Sized(Capabilities capabilities) =>
        capabilities.Count != CountCost.Unknown && capabilities.Access == AccessKind.Indexed;

    private static Array Filled(Type element, int length, IEnumerable<object> items)
    {
        var made = Array.CreateInstance(element, length);
        var at = 0;
        foreach (var item in items)
        {
            made.SetValue(item, at++);
        }

        return made;
    }

    private Array Gathered(Type element, IEnumerable<object> items)
    {
        var held = new List<object>();
        foreach (var item in items)
        {
            held.Add(item);
        }

        return held.Count == 0 ? Empty(element) : Filled(element, held.Count, held);
    }
}
