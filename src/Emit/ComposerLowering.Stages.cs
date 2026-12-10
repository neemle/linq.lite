using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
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
        var last = new[] { new CsParameter(Cs.RawType(StateType(from.Parameters)), state) }
            .Concat(program.Parameters.Skip(from.Parameters).Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id])));
        methods.Add(Build(methodName, Type(program.Returns), last.ToArray(), MethodStatements(from.Checks, Deconstruct(state, from.Parameters)).ToArray()));
        return methods;
    }

    internal static string StageName(string methodName, int index) => methodName + "Stage" + (index + 1);

    private CsMethod Stage(string name, string state, ProgramStage from, ProgramStage to)
    {
        var parameters = new List<CsParameter>();
        if (from.Parameters > 0) parameters.Add(new CsParameter(Cs.RawType(StateType(from.Parameters)), state));
        parameters.AddRange(program.Parameters.Skip(from.Parameters).Take(to.Parameters - from.Parameters).Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id])));
        var body = new List<CsStatement>();
        if (from.Parameters > 0) body.Add(Deconstruct(state, from.Parameters));
        foreach (var check in program.Checks.Skip(from.Checks).Take(to.Checks - from.Checks)) Lower(check, body);
        var names = program.Parameters.Take(to.Parameters).Select(p => parameterNames[p.Id]).ToArray();
        body.Add(Cs.Return(Cs.RawExpression(names.Length == 1 ? names[0] : "(" + string.Join(", ", names) + ")")));
        return Build(name, Cs.RawType(StateType(to.Parameters)), parameters.ToArray(), body.ToArray());
    }

    private string StateType(int count)
    {
        var types = program.Parameters.Take(count).Select(p => p.Type.Display).ToArray();
        return types.Length == 1 ? types[0] : "(" + string.Join(", ", types) + ")";
    }

    private CsStatement Deconstruct(string state, int count)
    {
        var names = program.Parameters.Take(count).Select(p => parameterNames[p.Id]).ToArray();
        return Cs.RawStatement(names.Length == 1 ? $"var {names[0]} = {state};" : $"var ({string.Join(", ", names)}) = {state};");
    }
}
