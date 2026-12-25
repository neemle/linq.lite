using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Cast converts each element as it is reached; OfType goes on with the elements its type test takes.
internal sealed class ConversionForm : IStageForm
{
    public static readonly ConversionForm Converting = new(false);

    public static readonly ConversionForm Testing = new(true);

    private readonly bool _tests;

    private ConversionForm(bool tests) => _tests = tests;

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) => [];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var upcast = shape.Plan.Stages[stage].Upcast;
        if (upcast && discard)
        {
            return current;
        }

        var value = "value" + stage;
        var element = shape.Element(stage + 1);
        var read = NodeFactory.NullForgiving(Cs.Id(current));
        var held = NodeFactory.Cast(Cs.Type("object"), read);
        if (!_tests)
        {
            body.Add(Cs.Local(element, value, upcast ? read : NodeFactory.Cast(element, held)));
            return value;
        }

        var found = NodeFactory.Is(held, Cs.DeclarationPattern(TypeSpelling.Leading(element), value));
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, found), Cs.Body(Cs.Continue())));
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];
}
