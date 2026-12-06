namespace Linq.Lite.Contracts.Build;

/// <summary>Provisional, not final SDK API (17.2): a reason a plan was rejected.</summary>
public readonly record struct PlanRejection(string ReasonCode, string Message);
