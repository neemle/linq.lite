using System.Collections.Immutable;

namespace LinqLite.Integration;

public sealed class CallTraversal(ImageAnalysis analysis)
{
    public WalkResult Walk(IEnumerable<int> roots)
    {
        var nodes = Discover(roots);
        Settle(nodes);
        foreach (var node in nodes)
        {
            node.Guard = Entered(node);
        }

        var unknown = nodes.SelectMany(node => analysis.Model(node.Method).Scan.Unknown);
        return new WalkResult(
            [.. nodes.SelectMany(Sites)],
            [.. unknown.Distinct().Order(StringComparer.Ordinal)]);
    }

    private List<TraversalNode> Discover(IEnumerable<int> roots)
    {
        var order = roots.Distinct().Select(method => new TraversalNode(method, true)).ToList();
        var known = order.ToDictionary(node => node.Method);
        for (var next = 0; next < order.Count; next++)
        {
            var caller = order[next];
            var edges = analysis.Model(caller.Method).Scan.Edges
                .OrderBy(edge => analysis.Name(edge.Method), StringComparer.Ordinal)
                .ThenBy(edge => edge.Instruction);
            foreach (var edge in edges)
            {
                if (!known.TryGetValue(edge.Method, out var callee))
                {
                    callee = new TraversalNode(edge.Method, false) { Parent = caller, Reached = edge };
                    known.Add(edge.Method, callee);
                    order.Add(callee);
                }

                callee.Incoming.Add((caller, edge.Instruction));
            }
        }

        return order;
    }

    private void Settle(List<TraversalNode> nodes)
    {
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var node in nodes.Where(node => node.Incoming.Count > 0))
            {
                changed |= Update(node);
            }
        }
    }

    private bool Update(TraversalNode node)
    {
        var edges = node.Incoming
            .Select(edge => (edge.Caller, Flags: analysis.Model(edge.Caller.Method).At(edge.Instruction)))
            .ToList();
        var loop = edges.Any(edge => edge.Caller.InLoop || edge.Flags.InLoop);
        var throwOnly = !node.Root && edges.All(edge => edge.Caller.ThrowOnly || edge.Flags.ThrowOnly);
        var open = node.Root
            || edges.Any(edge => edge.Caller.Unconditional && edge.Flags.Guard == Guard.Unconditional);
        var changed = loop != node.InLoop || throwOnly != node.ThrowOnly || open != node.Unconditional;
        node.InLoop = loop;
        node.ThrowOnly = throwOnly;
        node.Unconditional = open;
        return changed;
    }

    private Guard Entered(TraversalNode node)
    {
        if (node.Unconditional || node.Parent is not { } parent)
        {
            return Guard.Unconditional;
        }

        var at = analysis.Model(parent.Method).At(node.Reached!.Instruction).Guard;
        return at == Guard.Unconditional ? parent.Guard : at;
    }

    private IEnumerable<FoundSite> Sites(TraversalNode node)
    {
        var model = analysis.Model(node.Method);
        foreach (var site in model.Scan.Sites)
        {
            var own = model.At(site.Instruction);
            var flags = new BlockFlags(
                node.InLoop || own.InLoop,
                node.ThrowOnly || own.ThrowOnly,
                own.Guard == Guard.Unconditional ? node.Guard : own.Guard);
            var readable = site with { Subject = analysis.Readable(site.Subject) };
            yield return new FoundSite(readable, model.Name, flags, Path(node), Explanations.Label(readable, flags));
        }
    }

    private string Path(TraversalNode node)
    {
        var steps = new List<string>();
        var more = false;
        for (TraversalNode? at = node; at is not null; at = at.Parent)
        {
            var via = at.Reached?.Via is { Length: > 0 } how ? " (" + how + ")" : string.Empty;
            steps.Add(analysis.Name(at.Method) + via);
            more |= at.Incoming.Count > 1;
        }

        steps.Reverse();
        return string.Join(" > ", steps) + (more ? " (more paths exist)" : string.Empty);
    }
}
