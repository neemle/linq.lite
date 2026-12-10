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
    private readonly HashSet<int> usedSlots = [];

    private ComposerLowering(Program program, EmitOptions options)
    {
        this.program = program;
        this.options = options;
        names = new NameAllocator(options.NamePrefix, options.ReservedNames);
        labels = new LabelAllocator(names, options.NamePrefix);
    }

    /// <summary>Lowers a program to the helper method of that name. Throws <see cref="NameClashException"/> when a name the program fixes is taken, and <see cref="InvalidOperationException"/> for a malformed program.</summary>
    public static CsMethod LowerHelper(Program program, string methodName, EmitOptions options) => new ComposerLowering(program, options).Method(methodName);

    public static (IReadOnlyList<CsMethod> Methods, IReadOnlyList<(int Parameters, int Delegates)> Stages,
        IReadOnlyList<ChainStep> Chain) LowerHelpers(Program program, string methodName, EmitOptions options)
    {
        var lowering = new ComposerLowering(program, options);
        return (lowering.Methods(methodName), lowering.StageCuts(), lowering.ChainSteps());
    }

    private void Prepare()
    {
        labels.Analyse(program);
        foreach (var slot in program.Slots) slotNames[slot.Id.Value] = names.Claim("__arg" + slot.Id.Value);
        foreach (var parameter in program.Parameters) parameterNames[parameter.Id] = parameter.Exact ? names.Claim(parameter.Hint) : names.New(parameter.Hint);
    }

    private CsMethod Method(string methodName)
    {
        Prepare();
        var parameters = program.Parameters.Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id])).Concat(DelegateParameters()).ToArray();
        return Build(methodName, Type(program.Returns), parameters, MethodStatements(0).ToArray());
    }

    private CsMethod Build(string methodName, CsType returns, CsParameter[] parameters, CsStatement[] body) =>
        new(returns, methodName)
        {
            Modifiers = new[] { "internal", "static" },
            Parameters = parameters,
            TypeParameters = program.TypeParameters.Select(TypeParameterOf).ToArray(),
            Body = new CsBody(body),
        };

    private IEnumerable<CsParameter> DelegateParameters() =>
        program.Slots.Where(IsDelegate).Select(slot => new CsParameter(Type(slot.DelegateType), slotNames[slot.Id.Value]));

    /// <summary>A lambda that is a local function of the helper cannot be null, so the check of its argument is not written.</summary>
    private bool IsInlinedSlot(Expr value) => value is SlotRef reference && program.Slots.Any(s => s.Id == reference.Slot && !IsDelegate(s));

    private bool IsDelegate(SlotDecl slot) => slot.Inline == null || options.Lambdas == InlinePolicy.DelegatesOnly;

    // The body is lowered first so that a lambda the BCL never calls on this path (the selector of a Select before an Any over an array) leaves no local function behind: it would be a warning in the host.
    private IEnumerable<CsStatement> MethodStatements(int fromCheck, IEnumerable<CsStatement>? prelude = null)
    {
        var body = new List<CsStatement>();
        if (prelude != null) body.AddRange(prelude);
        foreach (var statement in program.Checks.Skip(fromCheck)) Lower(statement, body);
        for (var index = 0; index < program.Body.Length; index++)
        {
            Lower(program.Body[index], body);
            if (index == labels.DoneAfter) body.Add(Label(labels.DoneLabel!));
        }
        var output = new List<CsStatement>();
        foreach (var slot in program.Slots.Where(s => !IsDelegate(s) && usedSlots.Contains(s.Id.Value))) output.Add(InlineFunction(slot));
        output.AddRange(body);
        return output;
    }

    private CsStatement InlineFunction(SlotDecl slot) => slot.Inline switch
    {
        TextFragment text => Cs.RawStatement(text.Text),
        _ => throw new InvalidOperationException($"the slot {slot.Id.Value} holds a fragment the lowering does not place"),
    };

    // `where T : class, IComparable<T>, new()`: the kind words are Composer's constraint kinds, anything else is a type.
    private static TypeParameter TypeParameterOf(TypeParameterDecl declaration) => new(declaration.Name)
    {
        Constraints = declaration.Constraints.Select(c => c is "class" or "struct" or "unmanaged" or "notnull" or "new()" ? Cs.Constraint(c) : Cs.Constraint(Cs.RawType(c))).ToArray(),
    };

    private static CsType Type(TypeRef type) => Cs.RawType(type.Display);

    private static CsStatement Label(string name) => new(StatementKind.Label, Text: name) { Body = new CsBody(Cs.Empty()) };
}
