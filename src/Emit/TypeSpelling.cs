using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// C# writes ranks outermost first, int[][,] over int[,]; a foreach over a tuple type reads back as a deconstruction.
internal static class TypeSpelling
{
    private const string Each = "each";

    public static CsType ArrayOf(CsType element)
    {
        var ranks = new Stack<int>();
        var type = element;
        for (; type is { Form: TypeForm.Array, Element: { } inner }; type = inner)
        {
            ranks.Push(type.Rank);
        }

        return ranks.Aggregate(Cs.Array(type), Cs.Array);
    }

    // The variable of a foreach has no reference to give: a body that takes one reads it into a local first.
    public static CsStatement ForEach(CsType type, string name, CsExpression over, CsBody body) =>
        body.Statements.Any(statement => ReadOnce.ByReference(statement, name))
            ? Cs.ForEach(Leading(type), Each, over, Cs.Body([Cs.Local(type, name, Cs.Id(Each)), .. body.Statements]))
            : Cs.ForEach(Leading(type), name, over, body);

    private static CsType Leading(CsType type) => type switch
    {
        { Form: TypeForm.Array, Element: { } element } => Cs.Array(Leading(element), type.Rank),
        { Form: TypeForm.Nullable, Element: { } element } => Cs.Nullable(Leading(element)),
        _ => NodeFactory.Named(type),
    };
}
