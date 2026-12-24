using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The operators of a chain and the links, its terminal the last, that read a sequence of a wider element type.
internal sealed class UnitLinks
{
    private readonly IReadOnlyList<OperatorKind> _operators;
    private readonly HashSet<int> _views;

    private UnitLinks(IReadOnlyList<OperatorKind> operators, IEnumerable<int> views)
    {
        _operators = operators;
        _views = [.. views];
    }

    public int Count => _operators.Count;

    public OperatorKind this[int link] => _operators[link];

    public static UnitLinks Of(IEnumerable<OperatorKind> operators) => new(operators.ToList(), []);

    public static UnitLinks Of(IEnumerable<Stage> stages, bool viewedAtTheEnd)
    {
        var links = stages.ToList();
        var views = links.Select(stage => stage.Viewed).Append(viewedAtTheEnd)
            .Select((viewed, link) => (Viewed: viewed, Link: link));
        return new UnitLinks(
            links.Select(stage => stage.Operator).ToList(),
            views.Where(pair => pair.Viewed).Select(pair => pair.Link));
    }

    public UnitState? Read(UnitState state, int link) =>
        !_views.Contains(link) ? state : Count == 0 ? null : UnitTable.Viewed(state);

    public UnitEdge? Edge(UnitState state, int link) => Read(state, link)?.Edge(_operators[link]);

    public UnitLinks Take(int count) => Keep(Enumerable.Range(0, count));

    public UnitLinks Keep(IEnumerable<int> links)
    {
        var kept = links.ToList();
        return new UnitLinks(
            kept.Select(link => _operators[link]).ToList(),
            Enumerable.Range(0, kept.Count + 1)
                .Where(at => _views.Contains(at == kept.Count ? _operators.Count : kept[at])));
    }
}
