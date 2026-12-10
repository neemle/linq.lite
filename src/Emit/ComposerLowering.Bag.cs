using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private const int BagFrom = 8;

    private const string BagType = "object[]";

    private bool Bagged => Cuts().Count > BagFrom;

    private CsMethod BagStage(string name, string state, Cut from, Cut to)
    {
        var body = new List<CsStatement>();
        if (from.Parameters == 0) body.Add(Cs.RawStatement($"var {state} = new object[{BagSize()}];"));
        body.AddRange(BagWrites(state, from, to));
        var checks = program.Checks.Skip(from.Checks).Take(to.Checks - from.Checks).ToList();
        body.AddRange(BagReads(state, from, checks));
        foreach (var check in checks) Lower(check, body);
        body.Add(Cs.Return(Cs.RawExpression(state)));
        var added = Parameters(from.Parameters, to.Parameters).Concat(Delegates(from.Delegates, to.Delegates));
        var parameters = StateParameter(state, from).Concat(added).ToArray();
        return Build(name, Cs.RawType(BagType), parameters, body.ToArray()) with { Attributes = new[] { Inlining() } };
    }

    private int BagSize() => program.Parameters.Length + DelegateSlots().Count;

    private IEnumerable<CsStatement> BagWrites(string state, Cut from, Cut to)
    {
        for (var index = from.Parameters; index < to.Parameters; index++)
            yield return Cs.RawStatement($"{state}[{index}] = {parameterNames[program.Parameters[index].Id]}!;");
        var delegates = DelegateSlots();
        for (var index = from.Delegates; index < to.Delegates; index++)
            yield return Cs.RawStatement($"{state}[{program.Parameters.Length + index}] = {slotNames[delegates[index].Id.Value]}!;");
    }

    private IEnumerable<CsStatement> BagReads(string state, Cut cut, List<Stmt>? only)
    {
        var used = only == null ? null : only.OfType<NullCheck>().Select(check => check.Value).ToList();
        for (var index = 0; index < cut.Parameters; index++)
        {
            var parameter = program.Parameters[index];
            if (used != null && !used.Any(value => value is ParameterRef reference && reference.Parameter.Id == parameter.Id)) continue;
            var type = parameter.Type.Display;
            yield return Cs.RawStatement($"{type} {parameterNames[parameter.Id]} = ({type}){state}[{index}];");
        }
        var delegates = DelegateSlots();
        for (var index = 0; index < cut.Delegates; index++)
        {
            var slot = delegates[index];
            if (used != null && !used.Any(value => value is SlotRef reference && reference.Slot == slot.Id)) continue;
            var type = slot.DelegateType.Display;
            yield return Cs.RawStatement($"{type} {slotNames[slot.Id.Value]} = ({type}){state}[{program.Parameters.Length + index}];");
        }
    }
}
