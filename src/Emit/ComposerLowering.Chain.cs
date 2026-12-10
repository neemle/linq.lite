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
        var direct = ChainSteps().Where(step => step.Direct).Select(DirectParameter);
        var parameters = new[] { new CsParameter(Cs.RawType(RuntimeNames.StageValuesType), state) }.Concat(direct);
        var body = MethodStatements(program.Stages[^1].Checks, Reads(state));
        return Build(methodName, Type(program.Returns), parameters.ToArray(), body.ToArray());
    }

    private CsParameter DirectParameter(ChainStep step) => step.Index < program.Parameters.Length
        ? new CsParameter(Type(program.Parameters[step.Index].Type), parameterNames[program.Parameters[step.Index].Id])
        : new CsParameter(Type(DelegateSlots()[step.Index - program.Parameters.Length].DelegateType),
            slotNames[DelegateSlots()[step.Index - program.Parameters.Length].Id.Value]);

    private IEnumerable<CsStatement> Reads(string state)
    {
        var delegates = DelegateSlots();
        foreach (var step in ChainSteps().Where(step => step.Check == null && !step.Direct))
        {
            var read = step.Element == null ? $"Get<{step.Type}>" : $"GetArray<{step.Element}>";
            var name = step.Index < program.Parameters.Length
                ? parameterNames[program.Parameters[step.Index].Id]
                : slotNames[delegates[step.Index - program.Parameters.Length].Id.Value];
            yield return Cs.RawStatement($"{step.Type} {name} = {state}.{read}({step.Index});");
        }
    }

    private const int DirectLimit = 4;

    private const string OperandHint = "operand";

    private const string SourceHint = "source";

    private static bool IsSequenceOperand(Parameter parameter) =>
        (parameter.Hint == SourceHint || parameter.Hint.StartsWith(OperandHint, StringComparison.Ordinal))
        && parameter.Type.Display.EndsWith("[]", StringComparison.Ordinal);

    private ChainStep PutStep(int index) => index < program.Parameters.Length
        ? PutParameter(index, program.Parameters[index])
        : new ChainStep(index, DelegateSlots()[index - program.Parameters.Length].DelegateType.Display, null);

    private static ChainStep PutParameter(int index, Parameter parameter) => new(index, parameter.Type.Display, null,
        IsSequenceOperand(parameter) ? parameter.Type.Display[..^2] : null);

    internal IReadOnlyList<ChainStep> ChainSteps()
    {
        var steps = new List<ChainStep>();
        if (!program.Chained) return steps;
        var put = new HashSet<int>();
        var delegates = DelegateSlots();
        void Put(int index)
        {
            if (put.Add(index)) steps.Add(PutStep(index));
        }
        void PutParameters(int to)
        {
            for (var index = 0; index < to; index++) Put(index);
        }
        var checks = 0;
        foreach (var stage in program.Stages)
        {
            PutParameters(stage.Parameters);
            for (; checks < stage.Checks; checks++) Check(program.Checks[checks], steps, Put);
        }
        var tail = Enumerable.Range(0, program.Parameters.Length + delegates.Count).Where(index => !put.Contains(index));
        var direct = tail.Count() <= DirectLimit;
        foreach (var index in tail.ToList()) steps.Add(direct ? PutStep(index) with { Direct = true } : PutStep(index));
        return steps;
    }

    private void Check(Stmt check, List<ChainStep> steps, Action<int> put)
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
        put(program.Parameters.Length + at);
        steps.Add(new ChainStep(program.Parameters.Length + at, "", nullCheck.ParameterName));
    }
}
