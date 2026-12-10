namespace LinqLite.Emit;

public sealed record FoldResult(UnitState? State, RefusalReason? Refusal, int FailingLink)
{
    public bool Accepted => State is not null;

    internal static FoldResult Accept(UnitState state) => new(state, null, -1);

    internal static FoldResult Refuse(RefusalReason reason, int failingLink) => new(null, reason, failingLink);
}
