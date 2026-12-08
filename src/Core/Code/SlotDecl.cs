// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>How a slot is present in the helper: an inlined local function (its text is the fragment) or a delegate passed as a parameter named after the slot.</summary>
public sealed record SlotDecl(SlotId Id, TypeRef DelegateType, CodeFragment? Inline);
