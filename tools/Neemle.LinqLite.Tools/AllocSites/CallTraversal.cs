using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class CallTraversal(ImageAnalysis analysis)
{
    public ImmutableArray<FoundSite> Walk(IEnumerable<int> roots) => [.. Discover(roots).SelectMany(Sites)];

    // A method is entered once per set of facts that reaches it, so its sites are found once per path guard.
    private List<PathStep> Discover(IEnumerable<int> roots)
    {
        var steps = roots.Distinct().Select(method => new PathStep(method, PathFacts.Entry, null, null)).ToList();
        var known = steps.Select(step => (step.Method, step.Facts)).ToHashSet();
        for (var next = 0; next < steps.Count; next++)
        {
            var caller = steps[next];
            var model = analysis.Model(caller.Method);
            foreach (var edge in model.Scan.Edges)
            {
                var facts = caller.Facts.Then(model.At(edge.Instruction));
                if (known.Add((edge.Method, facts)))
                {
                    steps.Add(new PathStep(edge.Method, facts, caller, edge));
                }
            }
        }

        return steps;
    }

    private IEnumerable<FoundSite> Sites(PathStep step)
    {
        var model = analysis.Model(step.Method);
        foreach (var site in model.Scan.Sites)
        {
            var facts = step.Facts.Site(model.At(site.Instruction), site.Created);
            var what = site.What with { Subject = analysis.Readable(site.What.Subject) };
            yield return new FoundSite(what, facts, site.Unclassified, model.Name, Path(step));
        }
    }

    private string Path(PathStep step)
    {
        var names = new List<string>();
        for (PathStep? at = step; at is not null; at = at.Caller)
        {
            var via = at.Reached?.Via is { Length: > 0 } how ? " (" + how + ")" : string.Empty;
            names.Add(analysis.Name(at.Method) + via);
        }

        names.Reverse();
        return string.Join(" > ", names);
    }
}
