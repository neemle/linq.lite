using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// C# writes ranks outermost first, int[][,] over int[,]; in a foreach or a pattern a tuple reads as a deconstruction.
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

    public static string ArrayText(string element)
    {
        var at = element.Length;
        while (at > 0 && element[at - 1] == ']')
        {
            at = element.LastIndexOf('[', at - 1);
        }

        return element.Insert(at, "[]");
    }

    public static CsStatement ForEach(CsType type, string name, CsExpression over, CsBody body) =>
        body.Statements.Any(statement => ReadOnce.ByReference(statement, name))
            ? Cs.ForEach(Leading(type), Each, over, Cs.Body([Cs.Local(type, name, Cs.Id(Each)), .. body.Statements]))
            : Cs.ForEach(Leading(type), name, over, body);

    public static CsType Leading(CsType type) => type switch
    {
        { Form: TypeForm.Array, Element: { } element } => Cs.Array(Leading(element), type.Rank),
        { Form: TypeForm.Nullable, Element: { } element } => Cs.Nullable(Leading(element)),
        _ => NodeFactory.Named(type),
    };
}
