namespace Neemle.LinqLite.Emit;

/// <summary>How a lambda slot is present in the helper: as a local function (Inline) or as a delegate parameter (DelegatesOnly, the retry of the rewrite tool).</summary>
public enum InlinePolicy { Inline, DelegatesOnly }
