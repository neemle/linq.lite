using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private CsMethod ChainedHelper(string methodName)
    {
        Prepare();
        var state = names.New("state");
        var parameters = new[] { new CsParameter(Cs.RawType(RuntimeNames.StageValuesType), state) };
        var body = MethodStatements(program.Stages[^1].Checks, Reads(state));
        return Build(methodName, Type(program.Returns), parameters, body.ToArray());
    }

    private IEnumerable<CsStatement> Reads(string state)
    {
        for (var index = 0; index < program.Parameters.Length; index++)
        {
            var parameter = program.Parameters[index];
            var type = parameter.Type.Display;
            yield return Cs.RawStatement($"{type} {parameterNames[parameter.Id]} = {state}.Get<{type}>({index});");
        }
        var delegates = DelegateSlots();
        for (var index = 0; index < delegates.Count; index++)
        {
            var type = delegates[index].DelegateType.Display;
            var at = program.Parameters.Length + index;
            yield return Cs.RawStatement($"{type} {slotNames[delegates[index].Id.Value]} = {state}.Get<{type}>({at});");
        }
    }

    internal IReadOnlyList<ChainStep> ChainSteps()
    {
        var steps = new List<ChainStep>();
        if (!program.Chained) return steps;
        var put = new HashSet<int>();
        var delegates = DelegateSlots();
        void Put(int index, string type)
        {
            if (put.Add(index)) steps.Add(new ChainStep(index, type, null));
        }
        void PutParameters(int to)
        {
            for (var index = 0; index < to; index++) Put(index, program.Parameters[index].Type.Display);
        }
        var checks = 0;
        foreach (var stage in program.Stages)
        {
            PutParameters(stage.Parameters);
            for (; checks < stage.Checks; checks++) Check(program.Checks[checks], steps, Put);
        }
        PutParameters(program.Parameters.Length);
        for (var index = 0; index < delegates.Count; index++)
            Put(program.Parameters.Length + index, delegates[index].DelegateType.Display);
        return steps;
    }

    private void Check(Stmt check, List<ChainStep> steps, Action<int, string> put)
    {
        if (check is not NullCheck { Value: var value } nullCheck)
            throw new InvalidOperationException("a stage holds a check that is no null check");
        if (value is ParameterRef reference)
        {
            var index = program.Parameters.ToList().FindIndex(p => p.Id == reference.Parameter.Id);
            steps.Add(new ChainStep(index, "", nullCheck.ParameterName));
            return;
        }
        if (IsInlinedSlot(value)) return;
        var delegates = DelegateSlots();
        var at = delegates.FindIndex(slot => value is SlotRef found && found.Slot == slot.Id);
        put(program.Parameters.Length + at, delegates[at].DelegateType.Display);
        steps.Add(new ChainStep(program.Parameters.Length + at, "", nullCheck.ParameterName));
    }
}
