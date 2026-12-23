using System.Collections.Immutable;
using System.Text;
using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration;

public static class AllocCorpusWriter
{
    public const string TypeName = "AllocationCorpus";

    private const string Head = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + "public static class " + TypeName + "\n{\n";

    private const string Tail = "}\n\npublic static class Program\n{\n    public static void Main()\n    {\n    }\n}\n";

    public static AllocCorpus Write()
    {
        var text = new StringBuilder(Head);
        var groups = ImmutableArray.CreateBuilder<CorpusGroup>();
        var missed = ImmutableArray.CreateBuilder<NotCovered>();
        foreach (var shape in Shapes())
        {
            foreach (var layout in Enum.GetValues<CorpusLayout>())
            {
                if (CorpusMethod.Refusal(shape, layout) is { } reason)
                {
                    missed.Add(new NotCovered(Subject(shape.Terminal, shape.Root, layout) + " " + shape.Text, reason));
                    continue;
                }

                var name = "M" + groups.Count;
                text.Append(CorpusMethod.Of(shape, layout).Declaration(name));
                groups.Add(new CorpusGroup(name, shape.Terminal, shape.Root, layout, shape.Text));
            }
        }

        missed.AddRange(Unreached(groups));
        missed.AddRange(Families());
        return new AllocCorpus(text.Append(Tail).ToString(), groups.ToImmutable(), missed.ToImmutable());
    }

    public static string Subject(TerminalKind terminal, RootKind root, CorpusLayout layout) =>
        terminal + " over " + root + ", " + layout;

    private static IEnumerable<Shape> Shapes()
    {
        var table = ChainWalk.TableShapes();
        var longer = FamilySelections.All(table).Single(selection => selection.Family == ChainFamily.Length3);
        return table.Concat(longer.Shapes).DistinctBy(shape => shape.Key);
    }

    private static IEnumerable<NotCovered> Unreached(IReadOnlyCollection<CorpusGroup> groups)
    {
        var reached = groups.Select(group => Subject(group.Terminal, group.Root, group.Layout)).ToHashSet();
        return
            from terminal in Enum.GetValues<TerminalKind>()
            from root in Enum.GetValues<RootKind>()
            from layout in Enum.GetValues<CorpusLayout>()
            let subject = Subject(terminal, root, layout)
            where !reached.Contains(subject)
            select new NotCovered(subject, "no chain of the corpus reaches this combination");
    }

    private static IEnumerable<NotCovered> Families() =>
        Enum.GetValues<ChainFamily>()
            .Where(family => family is not (ChainFamily.Table or ChainFamily.Length3))
            .Select(family => new NotCovered(
                "oracle family " + family,
                "not compiled: it repeats terminals and roots the table and the three-link chains already reach"));
}
