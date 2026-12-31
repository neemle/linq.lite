using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

// The links of a spelled chain, and what an element is where they end: its int key and a value that types it.
internal sealed class SpelledLinks
{
    private readonly SpelledKind _kind;

    private readonly Shape _shape;

    private readonly StringBuilder _calls = new();

    private readonly List<string> _locals = [];

    private bool _selected;

    private bool _narrowed;

    public SpelledLinks(Shape shape, SpelledKind kind)
    {
        _shape = shape;
        _kind = kind;
        Witness = kind.Witness;
        KeyTemplate = kind.Key;
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            Add(shape.Operators[position], position);
        }
    }

    public string Calls => _calls.ToString();

    public List<string> Locals => _locals;

    public string Witness { get; private set; }

    public string KeyTemplate { get; private set; }

    public string Key(string element) => SpelledKind.Of(KeyTemplate, element);

    public string Element(string number) =>
        _narrowed ? number
        : _selected ? SpelledKind.Of(_kind.Selected, number)
        : _kind.Held ?? number;

    public string Projection() =>
        _narrowed ? "x => " + SpelledKind.Of(_kind.Key, "x")
        : _selected ? "x => " + SpelledKind.Of(_kind.Selected, SpelledKind.Of(_kind.Key, "x"))
        : "x => x";

    private void Add(OperatorKind op, int position)
    {
        var name = "link" + position;
        if (OperatorTraits.Filters(op))
        {
            Filter(op, name, position == ChainText.LastAt(_shape.Operators, OperatorTraits.Filters));
        }
        else if (OperatorTraits.Maps(op))
        {
            Map(op, name, position == ChainText.LastAt(_shape.Operators, OperatorTraits.Maps));
        }
        else
        {
            _calls.Append('.').Append(OperatorTraits.Method(op)).Append('(').Append(Argument(op)).Append(')');
        }
    }

    private string Argument(OperatorKind op) => op switch
    {
        OperatorKind.Skip => _kind.Skipped,
        OperatorKind.Take => "3",
        OperatorKind.Append or OperatorKind.Prepend => Element("9"),
        _ => throw new NotSupportedException("No spelling for " + op),
    };

    private void Filter(OperatorKind op, string name, bool last)
    {
        var flag = last ? "row.NullsWhere" : "false";
        var key = Key("x");
        _locals.Add(name + " = " + (OperatorTraits.Indexed(op)
            ? "Trace.TestAt(" + Witness + ", " + flag + ", (x, i) => Trace.PredI(\"where\", " + key + ", i, "
                + key + " != 0 && i < 4))"
            : "Trace.Test(" + Witness + ", " + flag + ", x => Trace.Pred(\"where\", " + key + ", " + key + " != 0))"));
        _calls.Append(".Where(").Append(name).Append(')');
    }

    private void Map(OperatorKind op, string name, bool last)
    {
        var flag = last ? "row.NullsSelect" : "false";
        var key = Key("x");
        var narrows = _selected && _kind.Narrows;
        _locals.Add(name + " = " + (narrows ? Narrowing(flag, key) : Selecting(op, flag, key)));
        _calls.Append(".Select(").Append(name).Append(')');
        Witness = "Trace.Out(" + name + ")";
        KeyTemplate = narrows ? "@" : _kind.SelectedKey;
        _selected = true;
        _narrowed |= narrows;
    }

    private string Narrowing(string flag, string key) =>
        "Trace.Make(" + Witness + ", " + flag + ", x => Trace.Map(\"back\", " + key + ", unchecked(" + key + " * 3)))";

    private string Selecting(OperatorKind op, string flag, string key) => OperatorTraits.Indexed(op)
        ? "Trace.MakeAt(" + Witness + ", " + flag + ", (x, i) => Trace.MadeAt(\"select\", " + key + ", i, "
            + SpelledKind.Of(_kind.Selected, "unchecked(" + key + " + i)") + "))"
        : "Trace.Make(" + Witness + ", " + flag + ", x => Trace.Made(\"select\", " + key + ", "
            + SpelledKind.Of(_kind.Selected, "unchecked(" + key + " + 1)") + "))";
}
