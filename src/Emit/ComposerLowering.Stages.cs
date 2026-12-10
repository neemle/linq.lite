using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private const string Inline = "global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining";

    private IReadOnlyList<CsMethod> Methods(string methodName)
    {
        if (program.Stages.IsEmpty) return [Method(methodName)];
        Prepare();
        var state = names.New("state");
        var methods = new List<CsMethod>();
        var from = new ProgramStage(0, 0);
        for (var index = 0; index < program.Stages.Length; index++)
        {
            methods.Add(Stage(StageName(methodName, index), state, from, program.Stages[index]));
            from = program.Stages[index];
        }
        var rest = Parameters(from.Parameters, program.Parameters.Length).Concat(DelegateParameters());
        var parameters = StateParameter(state, from.Parameters).Concat(rest);
        var body = MethodStatements(from.Checks, Deconstruct(state, from.Parameters));
        methods.Add(Build(methodName, Type(program.Returns), parameters.ToArray(), body.ToArray()));
        return methods;
    }

    internal static string StageName(string methodName, int index) => methodName + "Stage" + (index + 1);

    private CsMethod Stage(string name, string state, ProgramStage from, ProgramStage to)
    {
        var parameters = StateParameter(state, from.Parameters).Concat(Parameters(from.Parameters, to.Parameters));
        var body = new List<CsStatement>();
        if (from.Parameters > 0) body.Add(Deconstruct(state, from.Parameters));
        foreach (var check in program.Checks.Skip(from.Checks).Take(to.Checks - from.Checks)) Lower(check, body);
        body.Add(Cs.Return(Cs.RawExpression(Tuple(Names(to.Parameters)))));
        var stage = Build(name, Cs.RawType(StateType(to.Parameters)), parameters.ToArray(), body.ToArray());
        return stage with { Attributes = new[] { Inlining() } };
    }

    private static CsAttribute Inlining() => Cs.Attribute(
        Cs.RawType("global::System.Runtime.CompilerServices.MethodImpl"),
        Cs.Arg(Cs.RawExpression(Inline), null));

    private IEnumerable<CsParameter> StateParameter(string state, int count) =>
        count == 0 ? [] : [new CsParameter(Cs.RawType(StateType(count)), state)];

    private IEnumerable<CsParameter> Parameters(int from, int to) => program.Parameters.Skip(from).Take(to - from)
        .Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id]));

    private string[] Names(int count) => program.Parameters.Take(count).Select(p => parameterNames[p.Id]).ToArray();

    private static string Tuple(string[] parts) => parts.Length == 1 ? parts[0] : "(" + string.Join(", ", parts) + ")";

    private string StateType(int count) => Tuple(program.Parameters.Take(count).Select(p => p.Type.Display).ToArray());

    private CsStatement Deconstruct(string state, int count)
    {
        var names = Names(count);
        var target = names.Length == 1 ? names[0] : "(" + string.Join(", ", names) + ")";
        return Cs.RawStatement($"var {target} = {state};");
    }
}
