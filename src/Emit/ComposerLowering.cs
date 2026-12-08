using System.Collections.Immutable;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

/// <summary>
/// Maps a <see cref="Program"/> to Composer nodes (docs/design-stage-composition.md, 8.1): each node kind of the statement language is one case in a file named after it. The lowering writes no layout, Composer renders, formats and
/// validates. One instance lowers one program; it holds the names of the handles.
/// </summary>
public sealed partial class ComposerLowering
{
    private readonly Program program;
    private readonly EmitOptions options;
    private readonly NameAllocator names;
    private readonly LabelAllocator labels;
    private readonly Dictionary<int, string> parameterNames = [];
    private readonly Dictionary<int, string> localNames = [];
    private readonly Dictionary<int, string> slotNames = [];

    private ComposerLowering(Program program, EmitOptions options)
    {
        this.program = program;
        this.options = options;
        names = new NameAllocator(options.NamePrefix, options.ReservedNames);
        labels = new LabelAllocator(names, options.NamePrefix);
    }

    /// <summary>Lowers a program to the helper method of that name. Throws <see cref="NameClashException"/> when a name the program fixes is taken, and <see cref="InvalidOperationException"/> for a malformed program.</summary>
    public static CsMethod LowerHelper(Program program, string methodName, EmitOptions options) => new ComposerLowering(program, options).Method(methodName);

    private CsMethod Method(string methodName)
    {
        labels.Analyse(program);
        foreach (var slot in program.Slots) slotNames[slot.Id.Value] = names.Claim("__arg" + slot.Id.Value);
        foreach (var parameter in program.Parameters) parameterNames[parameter.Id] = names.New(parameter.Hint);
        var parameters = program.Parameters.Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id])).Concat(DelegateParameters()).ToArray();
        return new CsMethod(Type(program.Returns), methodName)
        {
            Modifiers = new[] { "internal", "static" },
            Parameters = parameters,
            Body = new CsBody(MethodStatements().ToArray()),
        };
    }

    private IEnumerable<CsParameter> DelegateParameters() =>
        program.Slots.Where(IsDelegate).Select(slot => new CsParameter(Type(slot.DelegateType), slotNames[slot.Id.Value]));

    private bool IsDelegate(SlotDecl slot) => slot.Inline == null || options.Lambdas == InlinePolicy.DelegatesOnly;

    private IEnumerable<CsStatement> MethodStatements()
    {
        var output = new List<CsStatement>();
        foreach (var slot in program.Slots.Where(s => !IsDelegate(s))) output.Add(InlineFunction(slot));
        foreach (var statement in program.Checks) Lower(statement, output);
        for (var index = 0; index < program.Body.Length; index++)
        {
            Lower(program.Body[index], output);
            if (index == labels.DoneAfter) output.Add(Label(labels.DoneLabel!));
        }
        return output;
    }

    private CsStatement InlineFunction(SlotDecl slot) => slot.Inline switch
    {
        TextFragment text => Cs.RawStatement(text.Text),
        _ => throw new InvalidOperationException($"the slot {slot.Id.Value} holds a fragment the lowering does not place"),
    };

    private static CsType Type(TypeRef type) => Cs.RawType(type.Display);

    private static CsStatement Label(string name) => new(StatementKind.Label, Text: name) { Body = new CsBody(Cs.Empty()) };
}
